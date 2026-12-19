using System;
using Il2CppInterop.Runtime;
using UnityEngine;
using Key = UnityEngine.InputSystem.Key;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.Game.UI;
using Il2Cppifapp.NativeTime;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Input;
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.Game.UI;
using ifapp.NativeTime;
#endif

namespace InFalsusChartExt
{
    /// <summary>Advances the sole native judge of a practice scene while that scene's Unity driver is disabled.</summary>
    internal sealed class PracticeNativeFrame
    {
        private const int ActivePhase = 3;
        private const byte Judging = 2;
        private readonly GameScene _scene;
        private readonly LogicalNotePlayer _player;
        private readonly IfceRef0010.IfceRef0026 _judge;
        private readonly PracticeNativeCompletion _completion;
        private readonly double[] _laneContactMs = new double[6];
        private double _gestureClockOrigin = double.NaN;
        private bool _ended, _ineligible, _reportedPending;
        internal bool OwnsAttempt => _completion.OwnsAttempt();

        internal PracticeNativeFrame(GameScene scene)
        {
            _completion = new PracticeNativeCompletion(scene);
            _scene = scene;
            _judge = GameScene.IfceRef0224;
            _player = LogicalNotePlayer.IfceRef0028;
            if (!SupportsJudge(_judge))
                throw new InvalidOperationException("Practice requires the standard free-play judge.");
            Array.Fill(_laneContactMs, double.NaN);
        }

        internal static bool SupportsJudge(IfceRef0010.IfceRef0026 judge) =>
            judge?.IfceRef0271 is { } mode && judge.IfceRef0270() is { } score &&
#if LAYER_CANVAS
            IL2CPP.il2cpp_object_get_class(mode.Pointer) == Il2CppClassPointerStore<IfceRef0010.IfceRef0408>.NativeClassPtr &&
#else
            IL2CPP.il2cpp_object_get_class(mode.Pointer) == Il2CppClassPointerStore<IfceRef0010.IfceRef0226>.NativeClassPtr &&
#endif
            !score.IfceRef0276 && (byte)score.IfceRef0277 == 3;

        internal bool Ended => _ended;
        internal bool SegmentTallyIncomplete { get; private set; }
        internal bool MaySubmit => _ended && !_ineligible && _completion.HasFeedback;

#if LAYER_CANVAS
        internal double PositionMs => _judge.IfceRef0405 * 1000d;
#else
        internal double PositionMs => _judge.IfceRef0084 * 1000d;
#endif

        internal void MarkAdjusted()
        {
            _ineligible = true;
            _completion.Discard();
        }

        internal bool TrySubmit() => MaySubmit && _completion.TrySubmit();

        internal void ReleaseControls()
        {
            if (!_completion.OwnsAttempt())
                return;
            _judge.IfceRef0145.IfceRef0278();
            for (int lane = 0; lane < _laneContactMs.Length; lane++)
                _scene.track.IfceRef0279(lane, false);
            Array.Fill(_laneContactMs, double.NaN);
        }

        internal bool ReadGround(Key key, bool down, double seconds, ref CurrentKeyboardModifiersState modifiers,
            double? chartTimeMs, double rate)
        {
            if (!CanAdvance() || key == Key.Escape)
                return false;
            if (!_ineligible)
            {
                if (down)
                    return _scene.IfceRef0244(key, seconds, ref modifiers);
                _scene.IfceRef0245(key, seconds, ref modifiers);
                return false;
            }
            if (chartTimeMs is not double chartMs || !double.IsFinite(seconds) || !double.IsFinite(chartMs))
                return false;

            double now = IfceRef0004.IfceRef0203.IfceRef0041;
            double eventMs = chartMs - Math.Max(0d, now - seconds) * rate * 1000d;
            SetAdjustedClock(eventMs);
            var input = _judge.IfceRef0145;
            input.IfceRef0280();
            var keys = IfceRef0010.IfceRef0268.IfceRef0172;
            var lanes = input.IfceRef0281;
            if (keys == null || lanes == null || keys.Length < _laneContactMs.Length ||
                lanes.Length != _laneContactMs.Length)
                throw new InvalidOperationException("The native practice key layout changed.");
            for (int lane = 0; lane < _laneContactMs.Length; lane++)
            {
                if (keys[lane] != key)
                    continue;
                _scene.track.IfceRef0279(lane, down);
                var state = lanes[lane];
                state.IfceRef0282 = down;
                state.IfceRef0283 = down;
                _laneContactMs[lane] = eventMs;
                lanes[lane] = state;
                break;
            }
            PublishLaneClock(now, eventMs);
            _judge.IfceRef0284(GestureClock(now, eventMs), _scene.IfceRef0285);
            PublishTrackEvents();
            return false;
        }

        internal void ReadPointer(Vector2 position, Vector2 auxiliary, Vector2 delta, double seconds, ref Ray ray,
            double? chartTimeMs, double rate)
        {
            if (!CanAdvance())
                return;
            if (!_ineligible)
            {
                _scene.IfceRef0286(position, auxiliary, delta, seconds, ref ray);
                ReplayPlayerCapture.ObservePracticePointer(_scene, delta.x, seconds);
                return;
            }
            if (chartTimeMs is not double chartMs || !double.IsFinite(seconds) || !double.IsFinite(chartMs) ||
                !float.IsFinite(delta.x))
                return;

            double now = IfceRef0004.IfceRef0203.IfceRef0041;
            double eventMs = chartMs - Math.Max(0d, now - seconds) * rate * 1000d;
            SetAdjustedClock(eventMs);
            PublishLaneClock(now, eventMs);
            double gestureTime = GestureClock(now, eventMs);
            _judge.IfceRef0284(gestureTime, _scene.IfceRef0285);
            _judge.IfceRef0145.IfceRef0280();
            _judge.IfceRef0230(gestureTime, delta);
            _scene.track.IfceRef0231(_judge.IfceRef0041);
            _scene.track.IfceRef0232(_judge.IfceRef0287);
            PublishTrackEvents();
        }

        // The caller has confirmed that the native audio worker belongs to this scene.
        internal void TickUnadjusted()
        {
            if (_ineligible)
                throw new InvalidOperationException("Adjusted practice cannot advance the native completion branch.");
            if (!CanAdvance())
                return;

            var feedback = _scene.IfceRef0285;
            var audio = GameScene.IfceRef0288();
            if (audio == null || !audio.IfceRef0289())
                return;
            DrainFeedback(originalNaturalEnd: false);
            if (_ended)
                return;

            double clock = IfceRef0010.IfceRef0026.IfceRef0290(audio, GameScene.IfceRef0275(), _judge.IfceRef0291 / 1000d, _judge.IfceRef0271) * 1000d;
            if (!double.IsFinite(clock))
                throw new InvalidOperationException("Practice gameplay time is unavailable.");

            // Advance with the independent frame driver until we have a full
            // tally. A delayed game frame must never enter the original
            // fallback that forces the tally and publishes a shared flag.
            if (PositionMs >= _player.IfceRef0225 && HasCompleteTally())
            {
                _judge.IfceRef0292(feedback);
                DrainFeedback(originalNaturalEnd: PositionMs >= _player.IfceRef0225 && HasCompleteTally());
            }
            else
            {
                AdvanceJudge(clock);
                DrainFeedback(originalNaturalEnd: false);
                if (clock >= _player.IfceRef0226 + 2000d && !HasCompleteTally())
                    _ended = true;
            }
            UpdatePresentation(recordHistory: true);
        }

        internal void TickAdjusted(double chartTimeMs, PlaybackRange range, double rate, PracticeRateMetrics metrics = null)
        {
            double endMs = range.EndMs;
            if (!_ineligible || !double.IsFinite(chartTimeMs) || !double.IsFinite(endMs))
                throw new InvalidOperationException("Adjusted practice time is invalid.");
            if (!CanAdvance())
                return;

            long tick = metrics == null ? 0 : PracticeRateMetrics.Timestamp();
            DrainFeedback(originalNaturalEnd: false);
            metrics?.Feedback.Add(tick);
            if (_ended)
                return;
            // The private model has no later notes, but a retained note can
            // still be within its normal late judgment window at B.
            tick = metrics == null ? 0 : PracticeRateMetrics.Timestamp();
            AdvanceJudge(chartTimeMs);
            metrics?.Advance.Add(tick);
            tick = metrics == null ? 0 : PracticeRateMetrics.Timestamp();
            DrainFeedback(originalNaturalEnd: false);
            metrics?.Feedback.Add(tick);
            if (chartTimeMs >= endMs)
            {
#if LAYER_CANVAS
                _judge.IfceRef0405 = endMs / 1000d;
#else
                _judge.IfceRef0084 = endMs / 1000d;
#endif
                var snapshot = CompletionSample(chartTimeMs, endMs).Score;
                bool timeout = chartTimeMs >= endMs + 2000d;
                if (snapshot.AllLiveRecordsProcessed && _scene.IfceRef0285.Count == 0 &&
                    HasLiveRecords(snapshot.CompiledRecordCount))
                    _ended = true;
                else
                {
                    if (!_reportedPending || timeout)
                    {
                        _reportedPending = true;
                        ChartExtMod.Log.Msg($"[Practice] tally timeout={timeout} A={range.StartMs:F1} B={endMs:F1} " +
                            $"rate={rate:F2} auto={PracticeRuntime.PracticeAutoplayActive} initial={snapshot.ScoreRecordCount} " +
                            $"live={snapshot.CompiledRecordCount} processed={snapshot.ProcessedRecordCount} " +
                            $"classified={snapshot.Classified} feedback={_scene.IfceRef0285.Count}");
                    }
                    if (timeout) _ended = SegmentTallyIncomplete = true;
                }
            }
            UpdatePresentation(recordHistory: false);
        }

        private bool CanAdvance()
        {
            if (!_completion.OwnsAttempt())
                throw new InvalidOperationException("The practice judge or chart owner changed.");
            return !_ended && (int)GameScene.IfceRef0275() == ActivePhase && (byte)IfceRef0010.IfceRef0026.IfceRef0229 == Judging;
        }

        private bool HasLiveRecords(int count)
        {
            var records = _player.IfceRef0222.IfceRef0266;
            var array = records?._object;
            if (array == null || array.Pointer == IntPtr.Zero || records._index < 0 || count > records._length)
                return false;
            int capacity = System.Runtime.InteropServices.Marshal.ReadInt32(
                array.Pointer + NativeLayoutCatalog.ArrayLengthOffset);
            return (long)records._index + records._length <= capacity;
        }

        private bool HasCompleteTally()
            => ReplayAutoRecording<ReplayConsumedInput>.IncludesEveryJudgment(CompletionSample(0d, 0d));

        private ReplayCompletionSample CompletionSample(double chartMs, double earliestMs)
        {
            var score = _judge.IfceRef0270();
            return new ReplayCompletionSample(chartMs, earliestMs, new StandardScoreSnapshot(
                _player.IfceRef0222.IfceRef0267, score.IfceRef0293, score.IfceRef0294, score.IfceRef0295, score.IfceRef0296, score.IfceRef0297,
                score.IfceRef0298, score.IfceRef0299, score.IfceRef0300, score.IfceRef0301));
        }

        private void AdvanceJudge(double chartTimeMs)
        {
            double now = IfceRef0004.IfceRef0203.IfceRef0041;
            double gestureTime = _ineligible ? GestureClock(now, chartTimeMs) : now;
            _judge.IfceRef0145.IfceRef0280();
            _judge.IfceRef0230(gestureTime, Vector2.zero);
            SetAdjustedClock(chartTimeMs);
            if (_ineligible)
                PublishLaneClock(now, chartTimeMs);
            _judge.IfceRef0284(gestureTime, _scene.IfceRef0285);
            var encounter = _judge.IfceRef0270().IfceRef0302;
            _judge.IfceRef0303(ref encounter, _scene.IfceRef0285);
        }

        private double GestureClock(double realSeconds, double chartMs)
        {
            if (double.IsNaN(_gestureClockOrigin))
                _gestureClockOrigin = realSeconds - chartMs / 1000d;
            return _gestureClockOrigin + chartMs / 1000d;
        }

        private void SetAdjustedClock(double chartTimeMs)
        {
#if LAYER_CANVAS
            _judge.IfceRef0405 = chartTimeMs / 1000d;
#else
            _judge.IfceRef0084 = chartTimeMs / 1000d;
#endif
            _judge.IfceRef0304 = new IfceRef0002.IfceRef0305 { IfceRef0306 = NativeStopwatch.GetTimestamp() };
        }

        private void PublishLaneClock(double now, double chartTimeMs)
        {
            var lanes = _judge.IfceRef0145.IfceRef0281;
            if (lanes == null || lanes.Length != _laneContactMs.Length)
                throw new InvalidOperationException("The practice input array no longer has six lanes.");
            for (int lane = 0; lane < _laneContactMs.Length; lane++)
            {
                if (!double.IsFinite(_laneContactMs[lane]))
                    continue;
                var state = lanes[lane];
                state.IfceRef0307 = now - Math.Max(0d, chartTimeMs - _laneContactMs[lane]) / 1000d;
                lanes[lane] = state;
            }
        }

        private void PublishTrackEvents()
        {
            Il2CppSystem.ReadOnlyMemory<IfceRef0008.IfceRef0169> events = _player.IfceRef0308();
            _scene.track.IfceRef0309(events.Span);
        }

        private void DrainFeedback(bool originalNaturalEnd)
        {
            var feedback = _scene.IfceRef0285;
            var score = _judge.IfceRef0270();
            while (feedback.Count > 0)
            {
                var item = feedback.Dequeue();
                if (_completion.Observe(item, originalNaturalEnd && !_ineligible))
                {
                    _ended = true;
                    if (_completion.HasFeedback)
                        ReplayPlayerCapture.SealPractice(_scene, CompletionSample(PositionMs, _player.IfceRef0225));
                    continue;
                }
                _scene.IfceRef0274(score, item);
            }
        }

        private void UpdatePresentation(bool recordHistory)
        {
            if (recordHistory)
            {
                _scene.IfceRef0272.IfceRef0310(_judge);
#if LAYER_CANVAS
                if (_judge.IfceRef0405 > _scene.IfceRef0136.IfceRef0311())
                    _scene.IfceRef0136.IfceRef0312(0f);
            }
            double duration = (_player.IfceRef0313() + 1d) / 1000d;
            if (duration > 0d)
                _scene.songInfoContainer.IfceRef0314((float)Math.Clamp(_judge.IfceRef0405 / duration, 0d, 1d));
#else
                if (_judge.IfceRef0084 > _scene.IfceRef0136.IfceRef0311())
                    _scene.IfceRef0136.IfceRef0312(0f);
            }
            double duration = (_player.IfceRef0313() + 1d) / 1000d;
            if (duration > 0d)
                _scene.songInfoContainer.IfceRef0314((float)Math.Clamp(_judge.IfceRef0084 / duration, 0d, 1d));
#endif
            var score = _judge.IfceRef0270();
            int pace = score.IfceRef0315();
            _scene.clearStateContainer.IfceRef0316(ClearStateContainer.IfceRef0317(ref score, pace), pace);
        }
    }
}
