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
        internal const double MinimumPlaybackRate = 0.50;
        internal const double MaximumPlaybackRate = 2.00;

        internal sealed class Restart
        {
            internal Restart(PracticeSelection selection)
            {
                Selection = selection;
            }

            internal PracticeSelection Selection { get; }

            internal bool IncludesHoldStart(double startTimeMs)
                => startTimeMs >= Selection.SeekTimeMs && startTimeMs < Selection.RangeEndMs;
        }

        internal sealed class SeekDrag { }

        private readonly double _firstChartTimeMs;
        private readonly double _lastChartTimeMs;
        private Restart _pending;
        private SeekDrag _drag;
        private double _dragTimeMs;
        private PracticeAudioClock _audioClock;
        private bool _rangeFinished;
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

        internal SeekDrag BeginSeekDrag(double chartTimeMs)
        {
            if (Active == null || _pending != null || _rangeFinished)
                return null;
            var selection = Active.Selection;
            if (!IsSeekTime(chartTimeMs, selection))
                return null;
            _dragTimeMs = chartTimeMs;
            _drag = new SeekDrag();
            return _drag;
        }

        internal bool TryPreviewSeek(SeekDrag drag, double chartTimeMs)
        {
            if (drag == null || !ReferenceEquals(drag, _drag))
                return false;
            var selection = Active.Selection;
            if (!IsSeekTime(chartTimeMs, selection))
                return false;
            _dragTimeMs = chartTimeMs;
            return true;
        }

        internal bool TryReleaseSeek(SeekDrag drag, out Restart restart)
        {
            restart = null;
            if (!CancelSeekDrag(drag))
                return false;
            return TryRequestRestart(Active.Selection with { SeekTimeMs = _dragTimeMs },
                out restart);
        }

        internal bool CancelSeekDrag(SeekDrag drag)
        {
            if (drag == null || !ReferenceEquals(drag, _drag))
                return false;
            _drag = null;
            return true;
        }

        // Stage once on release/restart. Publishing requires a new owned run ready
        // for this exact request; dragging and preparation do not replace Active.
        internal bool TryRequestRestart(PracticeSelection selection, out Restart restart)
        {
            restart = null;
            if (_closed ||
                !IsChartTime(selection.RangeStartMs) || !IsChartTime(selection.RangeEndMs) ||
                selection.RangeStartMs >= selection.RangeEndMs || !IsSeekTime(selection.SeekTimeMs, selection) ||
                !(selection.PlaybackRate >= MinimumPlaybackRate &&
                  selection.PlaybackRate <= MaximumPlaybackRate))
                return false;

            restart = new Restart(selection);
            _drag = null;
            _pending = restart;
            return true;
        }

        internal bool TryCommit(Restart restart)
        {
            if (restart == null || !ReferenceEquals(restart, _pending))
                return false;

            Active = restart;
            _pending = null;
            _audioClock = default;
            _rangeFinished = false;
            return true;
        }

        internal bool TryCancel(Restart restart)
        {
            if (restart == null || !ReferenceEquals(restart, _pending))
                return false;

            _pending = null;
            return true;
        }

        // sourceFrame and outputFrame share the same device sample clock.
        // measuredDelayFrames must come from this channel and the current DSP chain.
        internal bool TryAnchorAudio(Restart restart, double chartTimeMs, long sourceFrame,
            int measuredDelayFrames, int sampleRate)
        {
            if (restart == null || !ReferenceEquals(restart, Active) || _rangeFinished)
                return false;
            _audioClock = default;
            return IsChartTime(chartTimeMs) &&
                PracticeAudioClock.TryCreate(chartTimeMs, sourceFrame, measuredDelayFrames,
                    sampleRate, restart.Selection.PlaybackRate, out _audioClock);
        }

        internal bool TryReadAudioTime(Restart restart, long outputFrame, out double chartTimeMs)
        {
            chartTimeMs = default;
            if (restart == null || !ReferenceEquals(restart, Active) ||
                !_audioClock.TryRead(outputFrame, out double current))
                return false;

            chartTimeMs = Math.Min(current, restart.Selection.RangeEndMs);
            return true;
        }

        // The owner stops this attempt and opens the range menu on the one successful call.
        internal bool TryFinishRange(Restart restart, long outputFrame)
        {
            if (_rangeFinished || _pending != null ||
                !TryReadAudioTime(restart, outputFrame, out double chartTimeMs) ||
                chartTimeMs < restart.Selection.RangeEndMs)
                return false;

            _rangeFinished = true;
            _drag = null;
            _audioClock = PracticeAudioClock.Frozen(chartTimeMs, outputFrame);
            return true;
        }

        internal bool TryPauseAudio(Restart restart, long outputFrame)
        {
            if (!TryReadAudioTime(restart, outputFrame, out double chartTimeMs))
                return false;
            _audioClock = PracticeAudioClock.Frozen(chartTimeMs, outputFrame);
            return true;
        }

        internal void Close()
        {
            _closed = true;
            _pending = null;
            _drag = null;
            _audioClock = default;
            Active = null;
        }

        private bool IsChartTime(double value)
        {
            return value >= _firstChartTimeMs && value <= _lastChartTimeMs;
        }

        private static bool IsSeekTime(double value, PracticeSelection selection)
            => value >= selection.RangeStartMs && value < selection.RangeEndMs;
    }
}
