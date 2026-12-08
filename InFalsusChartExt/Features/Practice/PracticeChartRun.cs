using System;
using System.IO;

namespace InFalsusChartExt
{
    /// <summary>Owns the chart data and audio for a single independent practice visit.</summary>
    internal sealed class PracticeChartRun : IDisposable
    {
        private PracticeChartSource _source;
        private PracticeSession.Restart _published;
        private PracticeAttemptChart _chart;

        internal PracticeChartRun(PracticeChartSource source,
            double firstChartTimeMs, double lastChartTimeMs)
        {
            Session = new PracticeSession(firstChartTimeMs, lastChartTimeMs);
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        internal PracticeSession Session { get; }
        internal double StartMs => Session.FirstChartTimeMs;
        internal double EndMs => Session.LastChartTimeMs;
        internal PracticeAttemptChart ActiveChart => ReferenceEquals(Session.Active, _published) ? _chart : null;

        internal static bool TryOpen(PracticeChartSource source, IntPtr system,
            out PracticeChartRun run, out string error)
        {
            run = null;
            if (!PracticeAudioPlayback.TryGetSourceDurationMs(system, source.Audio, out double audioMs, out error))
                return false;
            var snapshot = source.Instantiate();
            var (start, end) = PracticeAttemptChart.GetTimeBounds(snapshot, audioMs);
            if (!double.IsFinite(start) || !double.IsFinite(end) || end <= start)
            {
                error = "This chart has no playable practice extent.";
                return false;
            }
            run = new PracticeChartRun(source, start, end);
            return true;
        }

        internal bool TryCommit(PracticeSession.Restart restart, IntPtr system, int pitchLatencyFrames, out string error)
            => TryCommitPrepared(restart, system, pitchLatencyFrames, null, out error);

        internal bool TryCommitPrepared(PracticeSession.Restart restart, IntPtr system,
            int pitchLatencyFrames, Action<PracticeAttemptChart> prepare, out string error)
        {
            error = null;
            if (_source == null || !Session.IsPending(restart))
                return false;

            PracticeAttemptChart prepared;
            try
            {
                prepared = new PracticeAttemptChart(_source.Instantiate(), restart);
                prepare?.Invoke(prepared);
            }
            catch (Exception failure) when (failure is InvalidDataException || failure is InvalidOperationException)
            {
                error = failure.Message;
                return false;
            }

            if (!Session.TryCommitWithAsset(restart, system, _source.Audio,
                prepared.AudioOffsetMs, pitchLatencyFrames, out error))
                return false;

            _published = restart;
            _chart = prepared;
            return true;
        }

        public void Dispose()
        {
            Session.Close();
            _published = null;
            _chart = null;
            _source?.Dispose();
            _source = null;
        }
    }
}
