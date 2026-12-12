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
        private readonly Il2Cpp_E._VD _judge;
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
        private readonly Il2Cpp_K._Sh[] _sustain = new Il2Cpp_K._Sh[3];
        private byte _sustainMask;
        private ReplaySeekAudio _seekClock;
        private ReplayRateAudio _rateClock;

        internal double ChartTimeMs => _judge._c * 1000d;
        internal bool IsRestoring => _restoring;
        internal bool UsesLocatedClock => _seekClock != null || _rateClock != null;
        internal bool HasCompleted => _next == _recording.Events.Length;

        internal ReplayNativeWatchDriver(GameScene scene, ReplayRecordedGame recording, double sensitivity)
        {
            _scene = scene;
            _recording = recording;
            _judge = GameScene._DN;
            var player = LogicalNotePlayer._Qe;
            var compiled = player?._ve;
            if (scene.enabled || _judge == null || player == null || compiled == null || scene._NN == null ||
                player.gameObject.Pointer != scene.gameObject.Pointer || GameScene._xn?.Pointer != scene.Pointer)
                throw new InvalidOperationException("Cannot bind the replay to the loaded game and judge.");

            _player = player.Pointer;
            _compiled = compiled.Pointer;
            _deadline = Time.realtimeSinceStartupAsDouble + 30.0;
            _judge._vEA = sensitivity;
        }

        internal bool Owns(Il2Cpp_E._VD judge) => judge != null && judge.Pointer == _judge.Pointer &&
            _scene != null && GameScene._xn?.Pointer == _scene.Pointer;

        internal bool TryTakeSkynoteAction(Il2Cpp_E._VD judge, out bool action)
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
            var player = LogicalNotePlayer._Qe;
            if (!Owns(GameScene._DN) || _scene.enabled || player?.Pointer != _player || player._ve?.Pointer != _compiled)
                throw new InvalidOperationException("Replay game ownership changed.");

            double now = Time.realtimeSinceStartupAsDouble;
            if (now >= _deadline)
                throw new InvalidOperationException("The replay audio clock did not advance.");
            if ((byte)Il2Cpp_E._VD._a != 2)
                return false;

            var audio = GameScene._nk();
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
            else if (audio != null && audio._GiA())
            {
                horizon = Il2Cpp_E._VD._wz(audio, GameScene._Nk(), _judge._VEA / 1000.0, _judge._wEA) * 1000.0;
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
                _judge._c = pauseAtMs.Value / 1000.0;
                reachedBoundary = true;
                return false;
            }
            // Render against the audio horizon once all due judgment phases have run.
            if (_next < entries.Length && entries[_next].ChartTimeMs > horizon)
                _judge._c = horizon / 1000.0;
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
                _judge._c = target / 1000d;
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
            var score = _judge._Lz();
            for (int i = 0; i < _sustain.Length; i++)
                if ((_sustainMask & (1 << i)) != 0)
                    _scene._Mk(score, _sustain[i]);
            _sustainMask = 0;
        }

        internal void RebaseDrawInput()
        {
            if (!_hasGroundDrawOffsets)
                return;
            IntPtr array = ReadInputArray();
            double now = Il2Cpp_k._sg._A;
            for (int lane = 0; lane < Lanes; lane++)
                Marshal.WriteInt64(InputSlot(array, lane), NativeLayoutCatalog.SkyJudge.InputLastInput,
                    BitConverter.DoubleToInt64Bits(now + _groundDrawOffsets[lane]));
        }

        internal int ConsumedEvents => _next;

        internal void FreezeDrawInput() => CaptureDrawInput(ReadInputArray(), Il2Cpp_k._sg._A);

        internal void HoldAtEnd(double chartTimeMs)
        {
            if (_next < _recording.Events.Length - 1)
                throw new InvalidOperationException("Replay completion preceded recorded input.");
            _next = _recording.Events.Length;
            _judge._c = chartTimeMs / 1000d;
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
                    _judge._Mz(entry.InputTimeSeconds, new Vector2(entry.Horizontal, 0f));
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

            _judge._c = entry.ChartTimeMs / 1000.0;
            var feedback = _scene._NN;
            if (feedback == null)
                throw new InvalidOperationException("The replay scene lost its feedback queue.");
            double localClock = Il2Cpp_k._sg._A;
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
            try { _judge._Oz(entry.InputTimeSeconds, feedback); }
            finally { _evaluating = _skynoteAction = false; }
            if (_restoring)
                CaptureDrawInput(array, localClock);
            DispatchFeedback();
        }

        private void PublishScore()
        {
            var score = _judge._Lz();
            var feedback = _scene._NN;
            if (score == null || feedback == null)
                throw new InvalidOperationException("The replay scene lost its score or feedback queue.");
            var encounter = score._BCb;
            _judge._Tz(ref encounter, feedback);
            DispatchFeedback();
            var clearState = _scene.clearStateContainer;
            if (clearState != null)
            {
                int pace = score._oMA();
                clearState._XBA(ClearStateContainer._xBA(ref score, pace), pace);
            }
        }

        private void DispatchFeedback()
        {
            var score = _judge._Lz();
            var feedback = _scene._NN;
            if (score == null || feedback == null)
                throw new InvalidOperationException("The replay scene lost its score or feedback queue.");
            while (feedback.Count > 0)
            {
                var item = feedback.Dequeue();
                // Ordinary judge presentation. Type 0x12 starts the real
                // results coroutine, and is deliberately outside this range.
                byte type = (byte)item._UBb;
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
                        (type == 0xD ? _scene.leftPlayerContainer : _scene.rightPlayerContainer)?._LcA();
                        continue;
                    }
                }
                _scene._Mk(score, item);
            }
        }

        private void SyncCursor()
        {
            var track = Track._a;
            if (track == null || track.Pointer != _scene.track?.Pointer)
                return;
            track._bBA(BitConverter.Int32BitsToSingle(Marshal.ReadInt32(_judge.Pointer, NativeLayoutCatalog.SkyJudge.CursorX)));
            track._BBA(BitConverter.Int32BitsToSingle(Marshal.ReadInt32(_judge.Pointer, NativeLayoutCatalog.SkyJudge.CursorRaw)));
        }
    }
}
