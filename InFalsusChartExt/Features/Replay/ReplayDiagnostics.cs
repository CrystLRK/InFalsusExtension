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
        internal ReplayFrameMetrics Metrics { get; private set; }
        private bool _disabled;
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
            FaultFrame = Metrics?.Frames ?? 0;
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
            if (capacity > Capacity) Metrics?.Grow();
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

        internal static void CountMove() => Active?.Metrics?.Move();

        internal static ReplayFrameMetrics.Scope TickStart()
        {
            var run = Active;
            if (run == null || run._disabled) return default;
            try
            {
                long now = Stopwatch.GetTimestamp();
                bool recording = ReplayRecordingPreference.Current?.Enabled == true;
                run.Metrics?.Preference(recording);
                if (ReplayNativeWatch.BlocksHotReload || PracticeRuntime.OwnsNativeGame ||
                    AutoplayRuntime.Enabled || AutoplayScoreGuard.UsedAutoplayThisChart ||
                    (byte)Il2Cpp_E._VD._a != 2 || TimingGroupRuntime.IsPauseLayerActive())
                {
                    run.Metrics?.Suspend();
                    return default;
                }
                run.Metrics ??= new ReplayFrameMetrics(recording);
                return run.Metrics.Next(UnityEngine.Time.frameCount, now);
            }
            catch
            {
                run._disabled = true;
                run.Metrics?.Suspend();
                return default;
            }
        }

        internal static void Finish(string why)
        {
            var run = Active;
            Active = null;
            if (run == null) return;
            try { run.Print(why); }
            catch { }
            try
            {
                if (run._disabled) Message($"g={run.Generation} sampling=interrupted");
                run.Metrics?.Print(run.Generation);
            }
            catch { }
            finally { run.Metrics = null; }
        }

        private void Print(string why)
        {
            Message($"g={Generation} chart={_chart} end={why} route={Route} owner={Scene:X}/{CompiledOwner:X} " +
                $"admission={Admission} pointer={PointerReady} began={Began} evaluated={FirstJudge} firstMs={FirstMs:F3} " +
                $"stage={Stage} firstStop={StopReason ?? "none"} atMs={FirstFaultMs:F3} frame={FaultFrame} eventsAtStop={FaultEvents} " +
                $"events={Events}/{Capacity} priorMs={PriorMs:F3} lastMs={ChartMs:F3} endMs={FinishMs:F3} " +
                $"compiled={Compiled} processed={Processed} classified={Classified} candidate={Candidate} " +
                $"before={Counts(_before)} after={(_readFinal ? Counts(_after) : "-")} " +
                $"arm={CandidateFailure ?? "-"} confirm={ConfirmationFailure ?? "-"} terminal={Terminal} rejected={RejectedSamples} lastSkip={Rejection ?? "-"}");
        }
    }
}
