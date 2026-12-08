using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;

namespace InFalsusChartExt
{
    internal enum ReplayRunEnd
    {
        Unknown,
        Natural,
        Failed,
        Forced,
        Abandoned,
    }

    // Captured from the same live attempt after judgment aggregation and
    // before any forced completion can fill the processed counter.
    internal readonly record struct ReplayCompletionSample(
        double ChartTimeMs, double EarliestEndMs, StandardScoreSnapshot Score);

    internal interface IReplayPlayerAttempt<T> where T : unmanaged
    {
        bool TryRecordConsumed(double chartTimeMs, ReplayInputPhase phase, T input);
        void Suspend();
        bool TryResumeAfterInputReset(double chartTimeMs);
    }

    // The player host owns this object on its scene/input thread. Its only
    // background work is writing a sealed, value-only replay.
    internal sealed class ReplayAutoRecording<T> where T : unmanaged
    {
        private readonly string _directory;
        private readonly IReplayInputCodec<T> _codec;
        private Attempt _active;
        private Task<string> _publication;
        private bool _enabled = true;

        internal ReplayAutoRecording(string directory, IReplayInputCodec<T> codec)
        {
            _directory = Path.GetFullPath(directory);
            _codec = codec ?? throw new ArgumentNullException(nameof(codec));
        }

        internal void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            if (!enabled)
                AbortActive();
        }

        // The owner must have identified a new player attempt. Retire any old
        // attempt before accepting its replacement, even on an ineligible start.
        internal IReplayPlayerAttempt<T> BeginPlayerAttempt(bool manualPlayer, ReplayFileIdentity identity,
            ReadOnlySpan<byte> gameplayParameters)
        {
            AbortActive();
            if (!_enabled || !manualPlayer || _publication is { IsCompleted: false })
                return null;
            _publication = null;
            _active = new Attempt(new ReplayRecordingSession<T>(identity, gameplayParameters, _codec));
            return _active;
        }

        internal void AbortActive()
        {
            var attempt = _active;
            _active = null;
            attempt?.Session.Abort();
        }

        internal bool Owns(IReplayPlayerAttempt<T> attempt) =>
            attempt != null && ReferenceEquals(_active, attempt);

        internal void AbortAttempt(IReplayPlayerAttempt<T> attempt)
        {
            if (Owns(attempt))
                AbortActive();
        }

        internal bool ObserveCompletionCandidate(IReplayPlayerAttempt<T> attempt,
            in ReplayCompletionSample beforeForcedCount)
        {
            if (!Owns(attempt))
                return false;
            _active.HasCompletionCandidate = IncludesEveryJudgment(beforeForcedCount);
            return _active.HasCompletionCandidate;
        }

        internal bool TryFinish(IReplayPlayerAttempt<T> attempt, ReplayRunEnd confirmedEnd,
            out Task<string> publication)
        {
            publication = null;
            if (!Owns(attempt))
                return false;
            var active = _active;
            _active = null;

            if (confirmedEnd != ReplayRunEnd.Natural || !active.HasCompletionCandidate)
            {
                active.Session.Abort();
                return false;
            }
            if (!active.Session.TryFinishNormally(out var save))
                return false;

            string time = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmssfffffff'Z'", CultureInfo.InvariantCulture);
            string path = Path.Combine(_directory, time + "-" + Guid.NewGuid().ToString("N") + ".replay");
            publication = _publication = Task.Run(() =>
            {
                Directory.CreateDirectory(_directory);
                if (!save.TryPublish(path))
                    throw new InvalidOperationException("Replay was already published.");
                return path;
            });
            return true;
        }

        internal static bool IncludesEveryJudgment(in ReplayCompletionSample sample)
        {
            var score = sample.Score;
            int total = score.CompiledRecordCount;
            return double.IsFinite(sample.ChartTimeMs) && double.IsFinite(sample.EarliestEndMs) &&
                sample.ChartTimeMs >= sample.EarliestEndMs && total >= 0 &&
                total == score.ScoreRecordCount && total == score.ProcessedRecordCount &&
                score.ExactEarly >= 0 && score.ExactLate >= 0 && score.NearEarly >= 0 &&
                score.NearLate >= 0 && score.Shiny >= 0 && score.Miss >= 0 &&
                (long)score.ExactEarly + score.ExactLate + score.NearEarly + score.NearLate +
                    score.Shiny + score.Miss == total;
        }

        private sealed class Attempt : IReplayPlayerAttempt<T>
        {
            internal readonly ReplayRecordingSession<T> Session;
            internal bool HasCompletionCandidate { get; set; }

            internal Attempt(ReplayRecordingSession<T> session) => Session = session;

            public bool TryRecordConsumed(double chartTimeMs, ReplayInputPhase phase, T input)
            {
                HasCompletionCandidate = false;
                return Session.TryRecordConsumed(chartTimeMs, phase, input);
            }

            public void Suspend()
            {
                HasCompletionCandidate = false;
                Session.Suspend();
            }

            public bool TryResumeAfterInputReset(double chartTimeMs)
            {
                if (!Session.TryResumeAfterInputReset(chartTimeMs))
                    return false;
                HasCompletionCandidate = false;
                return true;
            }
        }
    }
}
