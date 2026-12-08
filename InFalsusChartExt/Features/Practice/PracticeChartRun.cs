using System;
using System.IO;

namespace InFalsusChartExt
{
    /// <summary>Owns the chart data and audio for a single independent practice visit.</summary>
    internal sealed class PracticeChartRun : IDisposable
    {
        private PracticeCustomSelection.ChartSource _source;
        private PracticeSession.Restart _published;
        private PracticeAttemptChart _chart;

        internal PracticeChartRun(PracticeCustomSelection.ChartSource source,
            double firstChartTimeMs, double lastChartTimeMs)
        {
            Session = new PracticeSession(firstChartTimeMs, lastChartTimeMs);
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        internal PracticeSession Session { get; }
        internal PracticeAttemptChart ActiveChart => ReferenceEquals(Session.Active, _published) ? _chart : null;

        internal bool TryCommit(PracticeSession.Restart restart, IntPtr system, int pitchLatencyFrames, out string error)
        {
            error = null;
            if (_source == null || !Session.IsPending(restart))
                return false;

            PracticeAttemptChart prepared;
            try
            {
                prepared = _source.PrepareAttempt(restart);
            }
            catch (Exception failure) when (failure is InvalidDataException || failure is InvalidOperationException)
            {
                error = failure.Message;
                return false;
            }

            if (!Session.TryCommitWithAudio(restart, system, _source.AudioPath,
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
