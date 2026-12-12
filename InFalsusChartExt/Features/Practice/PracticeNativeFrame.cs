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
        private readonly Il2Cpp_E._VD _judge;
        private readonly PracticeNativeCompletion _completion;
        private readonly double[] _laneContactMs = new double[6];
        private double _gestureClockOrigin = double.NaN;
        private bool _ended, _ineligible, _reportedPending;
        internal bool OwnsAttempt => _completion.OwnsAttempt();

        internal PracticeNativeFrame(GameScene scene)
        {
            _completion = new PracticeNativeCompletion(scene);
            _scene = scene;
            _judge = GameScene._DN;
            _player = LogicalNotePlayer._Qe;
            if (!SupportsJudge(_judge))
                throw new InvalidOperationException("Practice requires the standard free-play judge.");
            Array.Fill(_laneContactMs, double.NaN);
        }

        internal static bool SupportsJudge(Il2Cpp_E._VD judge) =>
            judge?._wEA is { } mode && judge._Lz() is { } score &&
            IL2CPP.il2cpp_object_get_class(mode.Pointer) == Il2CppClassPointerStore<Il2Cpp_E._xe>.NativeClassPtr &&
            !score._aCb && (byte)score._bCb == 3;

        internal bool Ended => _ended;
        internal bool SegmentTallyIncomplete { get; private set; }
        internal bool MaySubmit => _ended && !_ineligible && _completion.HasFeedback;

        internal double PositionMs => _judge._c * 1000d;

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
            _judge._B._az();
            for (int lane = 0; lane < _laneContactMs.Length; lane++)
                _scene.track._GBA(lane, false);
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
                    return _scene._OvA(key, seconds, ref modifiers);
                _scene._fwA(key, seconds, ref modifiers);
                return false;
            }
            if (chartTimeMs is not double chartMs || !double.IsFinite(seconds) || !double.IsFinite(chartMs))
                return false;

            double now = Il2Cpp_k._sg._A;
            double eventMs = chartMs - Math.Max(0d, now - seconds) * rate * 1000d;
            SetAdjustedClock(eventMs);
            var input = _judge._B;
            input._Az();
            var keys = Il2Cpp_E._YD._JfA;
            var lanes = input._BEA;
            if (keys == null || lanes == null || keys.Length < _laneContactMs.Length ||
                lanes.Length != _laneContactMs.Length)
                throw new InvalidOperationException("The native practice key layout changed.");
            for (int lane = 0; lane < _laneContactMs.Length; lane++)
            {
                if (keys[lane] != key)
                    continue;
                _scene.track._GBA(lane, down);
                var state = lanes[lane];
                state._lfA = down;
                state._LfA = down;
                _laneContactMs[lane] = eventMs;
                lanes[lane] = state;
                break;
            }
            PublishLaneClock(now, eventMs);
            _judge._Oz(GestureClock(now, eventMs), _scene._NN);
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
                _scene._FwA(position, auxiliary, delta, seconds, ref ray);
                ReplayPlayerCapture.ObservePracticePointer(_scene, delta.x, seconds);
                return;
            }
            if (chartTimeMs is not double chartMs || !double.IsFinite(seconds) || !double.IsFinite(chartMs) ||
                !float.IsFinite(delta.x))
                return;

            double now = Il2Cpp_k._sg._A;
            double eventMs = chartMs - Math.Max(0d, now - seconds) * rate * 1000d;
            SetAdjustedClock(eventMs);
            PublishLaneClock(now, eventMs);
            double gestureTime = GestureClock(now, eventMs);
            _judge._Oz(gestureTime, _scene._NN);
            _judge._B._Az();
            _judge._Mz(gestureTime, delta);
            _scene.track._bBA(_judge._A);
            _scene.track._BBA(_judge._oEA);
            PublishTrackEvents();
        }

        // The caller has confirmed that the native audio worker belongs to this scene.
        internal void TickUnadjusted()
        {
            if (_ineligible)
                throw new InvalidOperationException("Adjusted practice cannot advance the native completion branch.");
            if (!CanAdvance())
                return;

            var feedback = _scene._NN;
            var audio = GameScene._nk();
            if (audio == null || !audio._GiA())
                return;
            DrainFeedback(originalNaturalEnd: false);
            if (_ended)
                return;

            double clock = Il2Cpp_E._VD._wz(audio, GameScene._Nk(), _judge._VEA / 1000d, _judge._wEA) * 1000d;
            if (!double.IsFinite(clock))
                throw new InvalidOperationException("Practice gameplay time is unavailable.");

            // Advance with the independent frame driver until we have a full
            // tally. A delayed game frame must never enter the original
            // fallback that forces the tally and publishes a shared flag.
            if (PositionMs >= _player._Xe && HasCompleteTally())
            {
                _judge._uz(feedback);
                DrainFeedback(originalNaturalEnd: PositionMs >= _player._Xe && HasCompleteTally());
            }
            else
            {
                AdvanceJudge(clock);
                DrainFeedback(originalNaturalEnd: false);
                if (clock >= _player._xe + 2000d && !HasCompleteTally())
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
                _judge._c = endMs / 1000d;
                var snapshot = CompletionSample(chartTimeMs, endMs).Score;
                bool timeout = chartTimeMs >= endMs + 2000d;
                if (snapshot.AllLiveRecordsProcessed && _scene._NN.Count == 0 &&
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
                            $"classified={snapshot.Classified} feedback={_scene._NN.Count}");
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
            return !_ended && (int)GameScene._Nk() == ActivePhase && (byte)Il2Cpp_E._VD._NEA == Judging;
        }

        private bool HasLiveRecords(int count)
        {
            var records = _player._ve._cd;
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
            var score = _judge._Lz();
            return new ReplayCompletionSample(chartMs, earliestMs, new StandardScoreSnapshot(
                _player._ve._Dd, score._cCb, score._CCb, score._gCb, score._GCb, score._hCb,
                score._HCb, score._iCb, score._ICb, score._DCb));
        }

        private void AdvanceJudge(double chartTimeMs)
        {
            double now = Il2Cpp_k._sg._A;
            double gestureTime = _ineligible ? GestureClock(now, chartTimeMs) : now;
            _judge._B._Az();
            _judge._Mz(gestureTime, Vector2.zero);
            SetAdjustedClock(chartTimeMs);
            if (_ineligible)
                PublishLaneClock(now, chartTimeMs);
            _judge._Oz(gestureTime, _scene._NN);
            var encounter = _judge._Lz()._BCb;
            _judge._Tz(ref encounter, _scene._NN);
        }

        private double GestureClock(double realSeconds, double chartMs)
        {
            if (double.IsNaN(_gestureClockOrigin))
                _gestureClockOrigin = realSeconds - chartMs / 1000d;
            return _gestureClockOrigin + chartMs / 1000d;
        }

        private void SetAdjustedClock(double chartTimeMs)
        {
            _judge._c = chartTimeMs / 1000d;
            _judge._xEA = new Il2Cpp_J._gg { _hwA = NativeStopwatch.GetTimestamp() };
        }

        private void PublishLaneClock(double now, double chartTimeMs)
        {
            var lanes = _judge._B._BEA;
            if (lanes == null || lanes.Length != _laneContactMs.Length)
                throw new InvalidOperationException("The practice input array no longer has six lanes.");
            for (int lane = 0; lane < _laneContactMs.Length; lane++)
            {
                if (!double.IsFinite(_laneContactMs[lane]))
                    continue;
                var state = lanes[lane];
                state._MfA = now - Math.Max(0d, chartTimeMs - _laneContactMs[lane]) / 1000d;
                lanes[lane] = state;
            }
        }

        private void PublishTrackEvents()
        {
            Il2CppSystem.ReadOnlyMemory<Il2Cpp_b._eA> events = _player._tb();
            _scene.track._FBA(events.Span);
        }

        private void DrainFeedback(bool originalNaturalEnd)
        {
            var feedback = _scene._NN;
            var score = _judge._Lz();
            while (feedback.Count > 0)
            {
                var item = feedback.Dequeue();
                if (_completion.Observe(item, originalNaturalEnd && !_ineligible))
                {
                    _ended = true;
                    if (_completion.HasFeedback)
                        ReplayPlayerCapture.SealPractice(_scene, CompletionSample(PositionMs, _player._Xe));
                    continue;
                }
                _scene._Mk(score, item);
            }
        }

        private void UpdatePresentation(bool recordHistory)
        {
            _scene.comboTextBackingObject.SetActive(false);
            if (recordHistory)
            {
                _scene._jo._MK(_judge);
                if (_judge._c > _scene._gN._jiA())
                    _scene._gN._JiA(0f);
            }
            double duration = (_player._Vb() + 1d) / 1000d;
            if (duration > 0d)
                _scene.songInfoContainer._QCA((float)Math.Clamp(_judge._c / duration, 0d, 1d));
            var score = _judge._Lz();
            int pace = score._oMA();
            _scene.clearStateContainer._XBA(ClearStateContainer._xBA(ref score, pace), pace);
        }
    }
}
