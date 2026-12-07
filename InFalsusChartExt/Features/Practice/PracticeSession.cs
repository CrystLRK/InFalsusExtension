using System;

namespace InFalsusChartExt
{
    internal readonly record struct PracticeSelection(
        double RangeStartMs,
        double RangeEndMs,
        double SeekTimeMs,
        double PlaybackRate);

    internal sealed class PracticeSession
    {
        internal sealed class Restart
        {
            internal Restart(PracticeSelection selection)
            {
                Selection = selection;
            }

            internal PracticeSelection Selection { get; }
        }

        private readonly double _firstChartTimeMs;
        private readonly double _lastChartTimeMs;
        private Restart _pending;
        private bool _closed;

        internal PracticeSession(double firstChartTimeMs, double lastChartTimeMs)
        {
            if (!double.IsFinite(firstChartTimeMs))
                throw new ArgumentOutOfRangeException(nameof(firstChartTimeMs));
            if (!double.IsFinite(lastChartTimeMs) || lastChartTimeMs <= firstChartTimeMs)
                throw new ArgumentOutOfRangeException(nameof(lastChartTimeMs));

            _firstChartTimeMs = firstChartTimeMs;
            _lastChartTimeMs = lastChartTimeMs;
        }

        internal Restart Active { get; private set; }

        // Stage once on release/restart. Publishing requires a new owned run ready
        // for this exact request; dragging and preparation do not replace Active.
        internal bool TryRequestRestart(PracticeSelection selection, out Restart restart)
        {
            restart = null;
            if (_closed ||
                !IsChartTime(selection.RangeStartMs) || !IsChartTime(selection.RangeEndMs) ||
                selection.RangeStartMs >= selection.RangeEndMs || !IsChartTime(selection.SeekTimeMs) ||
                !double.IsFinite(selection.PlaybackRate) || selection.PlaybackRate <= 0)
                return false;

            restart = new Restart(selection);
            _pending = restart;
            return true;
        }

        internal bool TryCommit(Restart restart)
        {
            if (restart == null || !ReferenceEquals(restart, _pending))
                return false;

            Active = restart;
            _pending = null;
            return true;
        }

        internal bool TryCancel(Restart restart)
        {
            if (restart == null || !ReferenceEquals(restart, _pending))
                return false;

            _pending = null;
            return true;
        }

        internal void Close()
        {
            _closed = true;
            _pending = null;
            Active = null;
        }

        private bool IsChartTime(double value)
        {
            return value >= _firstChartTimeMs && value <= _lastChartTimeMs;
        }
    }
}
