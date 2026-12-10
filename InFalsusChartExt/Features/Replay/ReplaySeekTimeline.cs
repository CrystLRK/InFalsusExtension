using System;

namespace InFalsusChartExt
{
    internal sealed class ReplaySeekTimeline
    {
        private readonly double[] _prefixHorizon;
        internal double DurationMs { get; }

        internal ReplaySeekTimeline(ReplayRecordedGame replay)
        {
            var events = replay.Events.Span;
            if (events.Length < 2 || events[^1].Kind != ReplayRecordedEventKind.Complete)
                throw new ArgumentException("Replay has no completion event.", nameof(replay));
            _prefixHorizon = new double[events.Length - 1];
            double horizon = double.NegativeInfinity;
            for (int i = 0; i < _prefixHorizon.Length; i++)
            {
                horizon = Math.Max(horizon, events[i].ChartTimeMs);
                _prefixHorizon[i] = horizon;
            }
            DurationMs = Math.Max(0d, Math.Max(horizon, events[^1].ChartTimeMs));
        }

        internal int EventLimit(double target)
        {
            int first = 0, last = _prefixHorizon.Length;
            while (first < last)
            {
                int middle = first + (last - first) / 2;
                if (_prefixHorizon[middle] <= target)
                    first = middle + 1;
                else
                    last = middle;
            }
            return first;
        }
    }
}
