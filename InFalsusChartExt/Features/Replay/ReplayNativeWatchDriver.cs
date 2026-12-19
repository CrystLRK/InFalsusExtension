using System;
using System.Runtime.InteropServices;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.Game;
using Il2Cppifapp.Game.Scenes.Game.UI;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.Game;
using ifapp.Game.Scenes.Game.UI;
#endif

namespace InFalsusChartExt
{
    // GameScene._uz is never called for this scene. It owns the normal
    // terminal dispatch; a replay advances only the recorded input phases.
    internal sealed class ReplayNativeWatchDriver
    {
        private const int Lanes = ReplayConsumedInput.GroundLaneCount;
        private const int EventsPerUpdate = 8192;
        private readonly ReplayRecordedGame _recording;
        private readonly GameScene _scene;
        private readonly IfceRef0010.IfceRef0026 _judge;
        private readonly IntPtr _player, _compiled;
        private readonly double[] _groundTimes = new double[Lanes];
        private readonly double[] _groundDrawOffsets = new double[Lanes];
        private bool _hasGroundDrawOffsets;
        private double _deadline, _lastHorizon = double.NegativeInfinity;
        private double _lastAudioTime, _lastAudioHorizon;
        private bool _audioStarted;
        private bool _evaluating, _skynoteAction;
        private uint _held, _flags;
        private int _next;
        private bool _restoring;
        private readonly IfceRef0012.IfceRef0269[] _sustain = new IfceRef0012.IfceRef0269[3];
        private byte _sustainMask;
        private ReplaySeekAudio _seekClock;
        private ReplayRateAudio _rateClock;

#if LAYER_CANVAS
        internal double ChartTimeMs => _judge.IfceRef0405 * 1000d;
#else
        internal double ChartTimeMs => _judge.IfceRef0084 * 1000d;
#endif
        internal bool IsRestoring => _restoring;
        internal bool UsesLocatedClock => _seekClock != null || _rateClock != null;
        internal bool HasCompleted => _next == _recording.Events.Length;

        internal ReplayNativeWatchDriver(GameScene scene, ReplayRecordedGame recording, double sensitivity)
        {
            _scene = scene;
            _recording = recording;
            _judge = GameScene.IfceRef0224;
            var player = LogicalNotePlayer.IfceRef0028;
            var compiled = player?.IfceRef0222;
            if (scene.enabled || _judge == null || player == null || compiled == null || scene.IfceRef0285 == null ||
                player.gameObject.Pointer != scene.gameObject.Pointer || GameScene.IfceRef0034?.Pointer != scene.Pointer)
                throw new InvalidOperationException("Cannot bind the replay to the loaded game and judge.");

            _player = player.Pointer;
            _compiled = compiled.Pointer;
            _deadline = Time.realtimeSinceStartupAsDouble + 30.0;
            _judge.IfceRef0334 = sensitivity;
        }

        internal bool Owns(IfceRef0010.IfceRef0026 judge) => judge != null && judge.Pointer == _judge.Pointer &&
            _scene != null && GameScene.IfceRef0034?.Pointer == _scene.Pointer;

        internal bool TryTakeSkynoteAction(IfceRef0010.IfceRef0026 judge, out bool action)
        {
            action = false;
            if (!_evaluating || !Owns(judge))
                return false;
            action = _skynoteAction;
            _skynoteAction = false;
            return true;
        }

        internal bool Tick(double? pauseAtMs, out bool reachedBoundary)
        {
            reachedBoundary = false;
            var player = LogicalNotePlayer.IfceRef0028;
            if (!Owns(GameScene.IfceRef0224) || _scene.enabled || player?.Pointer != _player || player.IfceRef0222?.Pointer != _compiled)
                throw new InvalidOperationException("Replay game ownership changed.");

            double now = Time.realtimeSinceStartupAsDouble;
            if (now >= _deadline)
                throw new InvalidOperationException("The replay audio clock did not advance.");
            if ((byte)IfceRef0010.IfceRef0026.IfceRef0001 != 2)
                return false;

            var audio = GameScene.IfceRef0288();
            double horizon;
            if (_rateClock != null)
            {
                if (!_rateClock.TryGetTime(out horizon)) return false;
            }
            else if (_seekClock != null)
            {
                if (!_seekClock.TryGetTime(out horizon))
                    return false;
            }
            else if (audio != null && audio.IfceRef0289())
            {
                horizon = IfceRef0010.IfceRef0026.IfceRef0290(audio, GameScene.IfceRef0275(), _judge.IfceRef0291 / 1000.0, _judge.IfceRef0271) * 1000.0;
                if (!_audioStarted || horizon > _lastAudioHorizon)
                {
                    _lastAudioHorizon = horizon;
                    _lastAudioTime = now;
                }
                _audioStarted = true;
            }
            else if (_audioStarted)
                horizon = _lastAudioHorizon + (now - _lastAudioTime) * 1000.0;
            else
                return false;
            if (!double.IsFinite(horizon))
                throw new InvalidOperationException("The replay audio clock is invalid.");
            if (horizon > _lastHorizon)
            {
                _lastHorizon = horizon;
                _deadline = now + 30.0;
            }

            var entries = _recording.Events.Span;
            int budget = EventsPerUpdate;
            bool evaluated = false;
            bool complete = false;
            bool reachedTime = pauseAtMs is double end && horizon >= end;
            while (_next < entries.Length && budget-- > 0)
            {
                ref readonly var entry = ref entries[_next];
                if (entry.ChartTimeMs > horizon || (pauseAtMs is double bound && entry.ChartTimeMs >= bound))
                    break;
                _next++;
                if (entry.Kind == ReplayRecordedEventKind.Complete)
                {
                    complete = true;
                    break;
                }
                Apply(entry);
                evaluated |= entry.Kind == ReplayRecordedEventKind.Evaluate;
            }
            if (evaluated)
                PublishScore();
            if (complete)
                return true;
            if (reachedTime && (_next >= entries.Length || entries[_next].ChartTimeMs >= pauseAtMs.Value))
            {
#if LAYER_CANVAS
                _judge.IfceRef0405 = pauseAtMs.Value / 1000.0;
#else
                _judge.IfceRef0084 = pauseAtMs.Value / 1000.0;
#endif
                reachedBoundary = true;
                return false;
            }
            // Render against the audio horizon once all due judgment phases have run.
            if (_next < entries.Length && entries[_next].ChartTimeMs > horizon)
#if LAYER_CANVAS
                _judge.IfceRef0405 = horizon / 1000.0;
#else
                _judge.IfceRef0084 = horizon / 1000.0;
#endif
            return false;
        }

        internal bool RestoreThrough(int endExclusive, double target)
        {
            if (endExclusive < _next)
                throw new InvalidOperationException("A replay judge cannot rewind in place.");
            var entries = _recording.Events.Span;
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            bool evaluated = false;
            _restoring = true;
            try
            {
                int remaining = 256;
                while (_next < endExclusive && remaining-- > 0)
                {
                    ref readonly var entry = ref entries[_next++];
                    Apply(entry);
                    evaluated |= entry.Kind == ReplayRecordedEventKind.Evaluate;
                    if (System.Diagnostics.Stopwatch.GetTimestamp() - start >= System.Diagnostics.Stopwatch.Frequency / 500)
                        break;
                }
                if (evaluated)
                    PublishScore();
                if (_next != endExclusive)
                    return false;
#if LAYER_CANVAS
                _judge.IfceRef0405 = target / 1000d;
#else
                _judge.IfceRef0084 = target / 1000d;
#endif
                return true;
            }
            finally { _restoring = false; }
        }

        internal void UseSeekClock(ReplaySeekAudio clock)
        {
            _seekClock = clock;
            _rateClock = null;
            ResetClock();
        }

        internal void UseRateClock(ReplayRateAudio clock)
        {
            _seekClock = null;
            _rateClock = clock;
            ResetClock();
        }

        private void ResetClock()
        {
            _lastHorizon = double.NegativeInfinity;
            _deadline = Time.realtimeSinceStartupAsDouble + 30.0;
            var score = _judge.IfceRef0270();
            for (int i = 0; i < _sustain.Length; i++)
                if ((_sustainMask & (1 << i)) != 0)
                    _scene.IfceRef0274(score, _sustain[i]);
            _sustainMask = 0;
        }

        internal void RebaseDrawInput()
        {
            if (!_hasGroundDrawOffsets)
                return;
            IntPtr array = ReadInputArray();
            double now = IfceRef0004.IfceRef0203.IfceRef0041;
            for (int lane = 0; lane < Lanes; lane++)
                Marshal.WriteInt64(InputSlot(array, lane), NativeLayoutCatalog.SkyJudge.InputLastInput,
                    BitConverter.DoubleToInt64Bits(now + _groundDrawOffsets[lane]));
        }

        internal int ConsumedEvents => _next;

        internal void FreezeDrawInput() => CaptureDrawInput(ReadInputArray(), IfceRef0004.IfceRef0203.IfceRef0041);

        internal void HoldAtEnd(double chartTimeMs)
        {
            if (_next < _recording.Events.Length - 1)
                throw new InvalidOperationException("Replay completion preceded recorded input.");
            _next = _recording.Events.Length;
#if LAYER_CANVAS
            _judge.IfceRef0405 = chartTimeMs / 1000d;
#else
            _judge.IfceRef0084 = chartTimeMs / 1000d;
#endif
            _sustainMask = 0;
            FreezeDrawInput();
        }

        private void CaptureDrawInput(IntPtr array, double clock)
        {
            for (int lane = 0; lane < Lanes; lane++)
                _groundDrawOffsets[lane] = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(
                    InputSlot(array, lane), NativeLayoutCatalog.SkyJudge.InputLastInput)) - clock;
            _hasGroundDrawOffsets = true;
        }

        private IntPtr ReadInputArray()
        {
            IntPtr array = Marshal.ReadIntPtr(_judge.Pointer, NativeLayoutCatalog.SkyJudge.InputStates);
            if (array == IntPtr.Zero || Marshal.ReadInt32(array, NativeLayoutCatalog.ArrayLengthOffset) < Lanes)
                throw new InvalidOperationException("The replay judge has no six-lane input array.");
            return array;
        }

        private static IntPtr InputSlot(IntPtr array, int lane) =>
            array + NativeLayoutCatalog.ArrayDataOffset + lane * NativeLayoutCatalog.SkyJudge.InputStateStride;

        private void Apply(in ReplayRecordedEvent entry)
        {
            switch (entry.Kind)
            {
                case ReplayRecordedEventKind.Anchor:
                    Marshal.WriteInt32(_judge.Pointer, NativeLayoutCatalog.SkyJudge.CursorRaw,
                        BitConverter.SingleToInt32Bits(entry.Horizontal));
                    Marshal.WriteInt32(_judge.Pointer, NativeLayoutCatalog.SkyJudge.CursorX,
                        BitConverter.SingleToInt32Bits(entry.LimitedCursor));
                    SyncCursor();
                    break;
                case ReplayRecordedEventKind.GroundDown:
                    _groundTimes[(int)entry.Data] = entry.InputTimeSeconds;
                    _held |= 1u << (int)entry.Data;
                    break;
                case ReplayRecordedEventKind.GroundUp:
                    _groundTimes[(int)entry.Data] = entry.InputTimeSeconds;
                    _held &= ~(1u << (int)entry.Data);
                    break;
                case ReplayRecordedEventKind.GroundFlags:
                    _flags = (uint)entry.Data;
                    break;
                case ReplayRecordedEventKind.GroundClockRefresh:
                    _groundTimes[(int)entry.Data] = entry.InputTimeSeconds;
                    break;
                case ReplayRecordedEventKind.PointerDelta:
                    _judge.IfceRef0230(entry.InputTimeSeconds, new Vector2(entry.Horizontal, 0f));
                    SyncCursor();
                    break;
                case ReplayRecordedEventKind.SkynoteAction:
                    _skynoteAction = true;
                    break;
                case ReplayRecordedEventKind.Evaluate:
                    Evaluate(entry);
                    break;
                default:
                    throw new InvalidOperationException("Unsupported input phase for this replay scene.");
            }
        }

        private void Evaluate(in ReplayRecordedEvent entry)
        {
            IntPtr array = ReadInputArray();

#if LAYER_CANVAS
            _judge.IfceRef0405 = entry.ChartTimeMs / 1000.0;
#else
            _judge.IfceRef0084 = entry.ChartTimeMs / 1000.0;
#endif
            var feedback = _scene.IfceRef0285;
            if (feedback == null)
                throw new InvalidOperationException("The replay scene lost its feedback queue.");
            double localClock = IfceRef0004.IfceRef0203.IfceRef0041;
            double offset = localClock - entry.GroundTimeSeconds;
            if (!double.IsFinite(offset))
                throw new InvalidOperationException("The recorded ground clock is invalid.");
            for (int lane = 0; lane < Lanes; lane++)
            {
                IntPtr slot = InputSlot(array, lane);
                uint bit = 1u << lane;
                double inputTime = _groundTimes[lane] + offset;
                if (!double.IsFinite(inputTime))
                    throw new InvalidOperationException("The replay ground input time is invalid.");
                Marshal.WriteByte(slot, NativeLayoutCatalog.SkyJudge.InputPressed, (_flags & bit) != 0 ? (byte)1 : (byte)0);
                Marshal.WriteByte(slot, NativeLayoutCatalog.SkyJudge.InputHeld, (_held & bit) != 0 ? (byte)1 : (byte)0);
                Marshal.WriteByte(slot, NativeLayoutCatalog.SkyJudge.InputConsumed, (_flags & (bit << Lanes)) != 0 ? (byte)1 : (byte)0);
                Marshal.WriteInt64(slot, NativeLayoutCatalog.SkyJudge.InputLastInput,
                    BitConverter.DoubleToInt64Bits(inputTime));
            }

            _evaluating = true;
            try { _judge.IfceRef0284(entry.InputTimeSeconds, feedback); }
            finally { _evaluating = _skynoteAction = false; }
            if (_restoring)
                CaptureDrawInput(array, localClock);
            DispatchFeedback();
        }

        private void PublishScore()
        {
            var score = _judge.IfceRef0270();
            var feedback = _scene.IfceRef0285;
            if (score == null || feedback == null)
                throw new InvalidOperationException("The replay scene lost its score or feedback queue.");
            var encounter = score.IfceRef0302;
            _judge.IfceRef0303(ref encounter, feedback);
            DispatchFeedback();
            var clearState = _scene.clearStateContainer;
            if (clearState != null)
            {
                int pace = score.IfceRef0315();
                clearState.IfceRef0316(ClearStateContainer.IfceRef0317(ref score, pace), pace);
            }
        }

        private void DispatchFeedback()
        {
            var score = _judge.IfceRef0270();
            var feedback = _scene.IfceRef0285;
            if (score == null || feedback == null)
                throw new InvalidOperationException("The replay scene lost its score or feedback queue.");
            while (feedback.Count > 0)
            {
                var item = feedback.Dequeue();
                // Ordinary judge presentation. Type 0x12 starts the real
                // results coroutine, and is deliberately outside this range.
                byte type = (byte)item.IfceRef0273;
                if (type > 0x11)
                    continue;
                if (_restoring)
                {
                    if (type is 0 or 1 or 3 or 6 or 9 or 10)
                        continue;
                    int sustain = type == 2 ? 0 : type == 4 ? 1 : type == 5 ? 2 : -1;
                    if (sustain >= 0)
                    {
                        _sustain[sustain] = item;
                        _sustainMask |= (byte)(1 << sustain);
                        continue;
                    }
                    if (type is 0xD or 0xE)
                    {
                        (type == 0xD ? _scene.leftPlayerContainer : _scene.rightPlayerContainer)?.IfceRef0335();
                        continue;
                    }
                }
                _scene.IfceRef0274(score, item);
            }
        }

        private void SyncCursor()
        {
            var track = Track.IfceRef0001;
            if (track == null || track.Pointer != _scene.track?.Pointer)
                return;
            track.IfceRef0231(BitConverter.Int32BitsToSingle(Marshal.ReadInt32(_judge.Pointer, NativeLayoutCatalog.SkyJudge.CursorX)));
            track.IfceRef0232(BitConverter.Int32BitsToSingle(Marshal.ReadInt32(_judge.Pointer, NativeLayoutCatalog.SkyJudge.CursorRaw)));
        }
    }
}
