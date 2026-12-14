using System;
using System.Buffers.Binary;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    internal sealed class ReplayOrdinaryGroundRecording : IReplayPlayerSource
    {
        private static readonly ReplayOrdinaryGroundRecording Instance = new();

        internal static void Register()
        {
            if (ReplayNativeGroundReceipt.SupportsCurrentProfile())
                ReplayPlayerCapture.BindSource(Instance);
        }

        public IDisposable Attach(GameScene scene, ReplayPlayerCapture capture)
        {
            if (capture.Official is { } official)
                return new Subscription(scene, capture, official.FirstNoteMs, false,
                    armedBeforeJudging: (byte)IfceRef0010.IfceRef0026.IfceRef0001 != 2);

            var frame = capture.Frame;
            var chart = frame.NativeChart;
            var blueprint = capture.Blueprint;
            if (chart == null || chart.Count == 0 ||
                chart.Count != chart.TapCount + chart.HoldCount + chart.FlickCount + chart.SkyAreaCount ||
                blueprint == null || !TryReadFirstNote(blueprint, out double first))
                return null;

            bool groundOnly = chart.Count == chart.TapCount + chart.HoldCount &&
                chart.BombCount == 0 && !(frame.Bombs?.Count > 0) && !(frame.Skynotes?.NativeIds.Count > 0);
            return new Subscription(scene, capture, first, groundOnly);
        }

        private static bool TryReadFirstNote(ValidatedCustomChartBlueprint blueprint, out double first)
        {
            // Frozen native note layout used by PracticeAttemptChart.
            const int stride = 128;
            var native = blueprint.Instantiate().Native;
            first = double.PositiveInfinity;
            for (int i = 0; i < native.NoteCount; i++)
            {
                var note = native.Notes.AsSpan(i * stride, stride);
                int side = BinaryPrimitives.ReadInt32LittleEndian(note[16..]);
                int type = BinaryPrimitives.ReadInt32LittleEndian(note[20..]);
                if (type is 1 or 2)
                {
                    int lane = BinaryPrimitives.ReadInt32LittleEndian(note[120..]);
                    int last = BinaryPrimitives.ReadInt32LittleEndian(note[124..]);
                    if (side is < 1 or > 3 || lane < 0 || last < lane || last >= ReplayConsumedInput.GroundLaneCount)
                        return false;
                }
                else if (type is not (4 or 5) || side != 4)
                    return false;
                first = Math.Min(first, BinaryPrimitives.ReadInt32LittleEndian(note[24..]));
            }
            return double.IsFinite(first);
        }

        private sealed class Subscription : IDisposable, IReplayNativeInputReceiptSink
        {
            private readonly GameScene _scene;
            private readonly ReplayPlayerCapture _capture;
            private readonly double _first;
            private readonly bool _groundOnly;
            private readonly bool _armedBeforeJudging;
            private readonly double[] _lastInput = new double[ReplayConsumedInput.GroundLaneCount];
            private ReplayNaturalGroundEnd.Candidate _terminal;
            private double _lastChartTime = double.NegativeInfinity;
            private ulong _tick;
            private bool _started, _disposed, _paused;

            internal Subscription(GameScene scene, ReplayPlayerCapture capture, double first, bool groundOnly,
                bool armedBeforeJudging = false)
            {
                _scene = scene;
                _capture = capture;
                _first = first;
                _groundOnly = groundOnly;
                _armedBeforeJudging = armedBeforeJudging;
            }

            public bool BeforeJudge(IfceRef0010.IfceRef0026 judge, double chartTimeMs)
            {
                _terminal = default;
                if (_disposed)
                    return false;

                bool resumed = _paused;
                if (resumed)
                {
                    _paused = false;
                    if (_started && !_capture.ResumeAfterInputReset(chartTimeMs))
                        return false;
                }
                if (!_started)
                {
                    bool late = !_armedBeforeJudging && chartTimeMs > _first - 150.0;
                    bool alreadyJudged = !late && judge.IfceRef0270()?.IfceRef0294 != 0;
                    if (late || alreadyJudged ||
                        !_capture.TryBegin(ReplayVersions.LocalRulesSha256, ReplayPrivateChartWatch.GroundParameters, _groundOnly))
                    {
                        _capture.Reject(late ? "late-first-sample" : alreadyJudged ? "judging-started" : "begin");
                        _capture.Abort();
                        return false;
                    }
                    _started = true;
                }
                if (!resumed && chartTimeMs < _lastChartTime)
                {
                    _capture.Reject("chart-clock-backwards");
                    _capture.Abort();
                    return false;
                }

                ReplayNaturalGroundEnd.TryArm(_scene, judge, chartTimeMs, out _terminal, _capture.Diagnostics);
                return true;
            }

            public void ObserveJudgeInput(in ReplayNativeInputReceipt receipt)
            {
                if (_disposed)
                    return;
                _lastChartTime = receipt.ChartTimeMs;
                if (!_groundOnly)
                {
                    if (_capture.HasVersionTwo)
                        _tick++;
                    else
                        _capture.Abort();
                    return;
                }
                for (int lane = 0; lane < _lastInput.Length; lane++)
                {
                    double time = receipt.Before.LastInputSeconds.At(lane);
                    if (_tick != 0 && _lastInput[lane] == time)
                        continue;
                    if (!_capture.Consumed(receipt.ChartTimeMs, ReplayInputPhase.GroundContact,
                            ReplayConsumedInput.Key(time, lane)))
                        return;
                    _lastInput[lane] = time;
                }

                if (_capture.Consumed(receipt.ChartTimeMs, ReplayInputPhase.GroundEvaluation,
                        ReplayConsumedInput.GroundEvaluation(receipt.GroundClockSeconds, receipt)))
                    _tick++;
            }

            public void ObserveFrameEnd()
            {
                if (_disposed)
                    return;
                if (TimingGroupRuntime.IsPauseLayerActive())
                {
                    _terminal = default;
                    if (!_paused && _started)
                        _capture.Suspend();
                    _paused = true;
                    return;
                }
                if (!_started || _paused || (byte)IfceRef0010.IfceRef0026.IfceRef0229 == 2)
                    return;

                var diag = _capture.Diagnostics;
                if (_tick != 0 && ReplayNaturalGroundEnd.TryConfirm(_scene, GameScene.IfceRef0224, _terminal, out var confirmed, diag))
                {
                    if (diag != null) diag.Terminal = "confirmed";
                    _capture.ObserveVerifiedCompletion(_tick, confirmed);
                    _capture.End(_tick, ReplayRunEnd.Natural);
                }
                else
                {
                    if (diag != null) diag.Terminal = _tick == 0 ? "no-tick" : "rejected";
                    _capture.Reject(_tick == 0 ? "no-tick" : "end-confirmation");
                    _capture.Abort();
                }
            }

            public void Dispose()
            {
                _disposed = true;
                _terminal = default;
            }
        }
    }
}
