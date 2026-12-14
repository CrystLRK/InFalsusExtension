using System;
using System.Diagnostics;

namespace InFalsusChartExt
{
    // Main-thread observations only. The diagnostics never own replay or scene objects.
    internal sealed class ReplayDiagnostics
    {
        internal static ReplayDiagnostics Active { get; private set; }
        internal readonly int Generation;
        private readonly string _chart;
        private struct Frame
        {
            internal int Number, Moves, Judges, Grows, Collections;
            internal long Capture, Hud, Span;
        }
        private const int BudgetMs = 12;
        private readonly Frame[] _worst = new Frame[8];
        private Frame _frame;
        private long _previous;
        private int _collections, _frames, _slow, _moves, _judges, _grows;
        private int _count, _min;
        internal string Route = "not-armed";
        internal string Admission = "not-examined";
        internal string Stage = "installed";
        internal string Terminal = "not-reached";
        internal string StopReason;
        internal int Events, Capacity;
        internal double ChartMs, FinishMs, FirstMs, PriorMs, FirstFaultMs;
        internal int Compiled, Processed, Classified, FaultEvents, FaultFrame;
        internal bool PointerReady, Began, Candidate, FirstJudge, Saved;
        internal long Scene, CompiledOwner;
        internal string CandidateFailure, ConfirmationFailure;
        internal int RejectedSamples;
        internal string Rejection;
        private ReplayDiagnostics(ChartRuntimeFrame frame)
        {
            Generation = frame.Generation;
            _chart = frame.ChartKey;
        }

        internal static void Begin(ChartRuntimeFrame frame)
        {
            Finish("switch");
            Active = new ReplayDiagnostics(frame);
        }

        internal static void Message(string text)
        {
            try { ChartExtMod.Log?.Msg("[ReplayDiag] " + text); }
            catch { }
        }

        internal void Identify(string route, IntPtr scene, IntPtr compiled)
        {
            Route = route;
            Scene = scene.ToInt64();
            CompiledOwner = compiled.ToInt64();
            Admission = "examined";
        }

        internal void Fail(string reason)
        {
            if (StopReason != null || Saved) return;
            StopReason = reason;
            FirstFaultMs = ChartMs;
            FaultEvents = Events;
            FaultFrame = _frames;
        }

        internal void Evaluation(double time)
        {
            PriorMs = ChartMs;
            ChartMs = time;
            if (!FirstJudge)
            {
                FirstJudge = true;
                FirstMs = time;
            }
        }

        internal void EventBuffer(int size, int capacity)
        {
            if (capacity > Capacity) ++_frame.Grows;
            Capacity = capacity;
            Events = size;
        }

        internal void Snapshot(double end, in StandardScoreSnapshot score)
        {
            FinishMs = end;
            Compiled = score.CompiledRecordCount;
            Processed = score.ProcessedRecordCount;
            Classified = (int)score.Classified;
        }

        internal static long Stamp() => Active == null ? 0 : Stopwatch.GetTimestamp();
        internal static void CountJudge()
        {
            if (Active is { } run) ++run._frame.Judges;
        }

        internal static void CountMove()
        {
            if (Active is { } run) ++run._frame.Moves;
        }

        internal static void CaptureElapsed(long start)
        {
            if (start != 0 && Active is { } run) run._frame.Capture += Stopwatch.GetTimestamp() - start;
        }

        internal static void HudElapsed(long start)
        {
            if (start != 0 && Active is { } run) run._frame.Hud += Stopwatch.GetTimestamp() - start;
        }

        internal void FrameEnd(int number)
        {
            if (_previous != 0 && _frame.Number == number) return;
            long now = Stopwatch.GetTimestamp();
            int gc = GC.CollectionCount(0);
            _moves += _frame.Moves;
            _judges += _frame.Judges;
            _grows += _frame.Grows;
            if (_previous != 0)
            {
                ++_frames;
                _frame.Span = now - _previous;
                _frame.Collections = gc - _collections;
                if (_frame.Span * 1000 >= Stopwatch.Frequency * BudgetMs)
                {
                    ++_slow;
                    if (_count < _worst.Length || _frame.Span > _worst[_min].Span)
                    {
                        int index = _count < _worst.Length ? _count++ : _min;
                        var sample = _frame;
                        sample.Number = number;
                        _worst[index] = sample;
                        _min = 0;
                        for (int i = 1; i < _count; i++)
                            if (_worst[i].Span < _worst[_min].Span) _min = i;
                    }
                }
            }
            _previous = now;
            _collections = gc;
            _frame = new Frame { Number = number };
        }

        private static double Ms(long ticks) => 1000.0 * ticks / Stopwatch.Frequency;

        internal static void Finish(string why)
        {
            var run = Active;
            Active = null;
            if (run == null) return;
            try { run.Print(why); }
            catch { }
        }

        private void Print(string why)
        {
            Message($"g={Generation} chart={_chart} end={why} route={Route} owner={Scene:X}/{CompiledOwner:X} " +
                $"admission={Admission} pointer={PointerReady} began={Began} evaluated={FirstJudge} firstMs={FirstMs:F3} " +
                $"stage={Stage} firstStop={StopReason ?? "none"} atMs={FirstFaultMs:F3} frame={FaultFrame} eventsAtStop={FaultEvents} " +
                $"events={Events}/{Capacity} priorMs={PriorMs:F3} lastMs={ChartMs:F3} endMs={FinishMs:F3} " +
                $"compiled={Compiled} processed={Processed} classified={Classified} candidate={Candidate} " +
                $"arm={CandidateFailure ?? "-"} confirm={ConfirmationFailure ?? "-"} terminal={Terminal} rejected={RejectedSamples} lastSkip={Rejection ?? "-"}");
            Message($"g={Generation} frames={_frames} slow12ms={_slow} judgeCalls={_judges} " +
                $"observedMoves={_moves} bufferGrowths={_grows} worst={_count}");
            for (int i = 0; i < _count; ++i)
            {
                var f = _worst[i];
                Message($"g={Generation} frame={f.Number} dt={Ms(f.Span):F2}ms capture={Ms(f.Capture):F3}ms " +
                    $"hud={Ms(f.Hud):F3}ms judgeCalls={f.Judges} observedMoves={f.Moves} growth={f.Grows} gc0={f.Collections}");
            }
        }
    }
}
