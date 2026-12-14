using System;

namespace InFalsusChartExt
{
    // Main-thread observations only. The diagnostics never own replay or scene objects.
    internal sealed class ReplayDiagnostics
    {
        internal static ReplayDiagnostics Active { get; private set; }
        internal readonly int Generation;
        private readonly string _chart;
        internal string Route = "not-armed";
        internal string Admission = "not-examined";
        internal string Stage = "installed";
        internal string Terminal = "not-reached";
        internal string StopReason;
        internal int Events, Capacity;
        internal double ChartMs, FinishMs, FirstMs, PriorMs, FirstFaultMs;
        internal int Compiled, Processed, Classified, FaultEvents;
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
            Capacity = capacity;
            Events = size;
        }

        private StandardScoreSnapshot _before, _after;
        private bool _readFinal;
        internal void AfterAggregation(in StandardScoreSnapshot score)
        {
            _after = score;
            _readFinal = true;
        }

        private static string Counts(in StandardScoreSnapshot s) =>
            $"{s.ProcessedRecordCount}/{s.Classified}/{s.CompiledRecordCount} [{s.ExactEarly},{s.ExactLate},{s.NearEarly},{s.NearLate},{s.Shiny},{s.Miss}]";

        internal void Snapshot(double end, in StandardScoreSnapshot score)
        {
            _before = score;
            _readFinal = false;
            FinishMs = end;
            Compiled = score.CompiledRecordCount;
            Processed = score.ProcessedRecordCount;
            Classified = (int)score.Classified;
        }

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
                $"stage={Stage} firstStop={StopReason ?? "none"} atMs={FirstFaultMs:F3} eventsAtStop={FaultEvents} " +
                $"events={Events}/{Capacity} priorMs={PriorMs:F3} lastMs={ChartMs:F3} endMs={FinishMs:F3} " +
                $"compiled={Compiled} processed={Processed} classified={Classified} candidate={Candidate} " +
                $"before={Counts(_before)} after={(_readFinal ? Counts(_after) : "-")} " +
                $"arm={CandidateFailure ?? "-"} confirm={ConfirmationFailure ?? "-"} terminal={Terminal} rejected={RejectedSamples} lastSkip={Rejection ?? "-"}");
        }
    }
}
