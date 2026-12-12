using System;

namespace InFalsusChartExt
{
    /// <summary>Owns the audible position and clock for one adjusted attempt.</summary>
    internal sealed class PracticeNativeAudio : IDisposable
    {
        private readonly PracticeAudioAsset _asset;
        private readonly Func<IDisposable> _retainSource;
        private readonly bool _custom;
        private readonly ReplayRateAudio.Cache _cache;
        internal ReplayRateAudio RateAudio => _stretched;
        private ReplaySeekAudio _native;
        private ReplayRateAudio _stretched;
        internal PracticeRateMetrics Metrics => _stretched?.Metrics;
        private bool _disposed;
        private bool _prepared, _scheduled;
        private bool _ownsNativeOffset;
        private PracticeSelection _selection;

        internal PracticeNativeAudio(PracticeAudioAsset asset, Func<IDisposable> retainSource, bool custom, ReplayRateAudio.Cache cache)
        {
            if (!asset.IsAvailable)
                throw new ArgumentException("Practice audio source is missing.", nameof(asset));
            _asset = asset;
            _retainSource = retainSource;
            _custom = custom;
            _cache = cache;
        }

        internal bool TryPrepare(PracticeSelection selection, decimal exactRate)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(PracticeNativeAudio));
            if (_scheduled)
                throw new InvalidOperationException("The previous practice segment is still scheduled.");
            if (!_prepared)
            {
                if (!double.IsFinite(selection.SeekTimeMs) || !double.IsFinite(selection.RangeEndMs) ||
                    selection.SeekTimeMs >= selection.RangeEndMs ||
                    !double.IsFinite(selection.PlaybackRate) || selection.PlaybackRate < .2d)
                    throw new ArgumentException("Invalid practice audio selection.", nameof(selection));
                if (!TryPause(selection.SeekTimeMs))
                    return false;
                _native.Prepare(selection.SeekTimeMs);
                _selection = selection;
                _prepared = true;
            }
            else if (_selection != selection)
                throw new InvalidOperationException("The prepared practice segment changed.");

            if (!_native.Prepared())
                return false;
            if (selection.PlaybackRate == 1d)
                return true;
            _stretched ??= new ReplayRateAudio(_native.RateOutput, _asset.Path, _asset.FileContext,
                _retainSource?.Invoke(), selection.SeekTimeMs, _native.OffsetMs, selection.PlaybackRate, selection.RangeEndMs,
                new PracticeRateMetrics(selection.PlaybackRate, selection.SeekTimeMs), _cache, exactRate);
            return _stretched.Prepared;
        }

        internal void Schedule(double leadInMs)
        {
            if (!_prepared || _scheduled)
                throw new InvalidOperationException("The practice track is not ready to start.");
            if (_stretched != null)
                _stretched.Schedule(leadInMs);
            else
                _native.Schedule(_selection.RangeEndMs, leadInMs);
            _scheduled = true;
        }

        internal bool TryGetTime(out double chartMs, out double remainingLeadMs, bool advanceAudio = true)
        {
            chartMs = _selection.SeekTimeMs;
            remainingLeadMs = 0d;
            if (!_scheduled || _disposed)
                return false;
            if (_stretched != null)
            {
                bool ready = _stretched.TryGetPracticeTime(out chartMs, out remainingLeadMs, advanceAudio);
                if (_stretched.Underrun)
                    throw new InvalidOperationException("Practice audio could not prepare the next sample buffer.");
                return ready;
            }
            return _native.TryGetPracticeTime(out chartMs, out remainingLeadMs);
        }

        internal bool TryPauseNative(double chartMs)
        {
            _native ??= ReplaySeekAudio.TryCapture(_custom);
            if (_native == null)
                return false;
            bool paused = _native.TryPauseNativeWorker(chartMs);
            _ownsNativeOffset |= paused;
            return paused;
        }

        internal bool TryResumeNative(long timestamp)
        {
            if (_native?.NativeWorkerPaused != true)
                return false;
            _native.ResumeNativeWorker(timestamp);
            return true;
        }

        internal bool TryFinishNativeResume() => _native?.TryFinishNativeResume() == true;

        internal bool Owns(IntPtr controller, IntPtr channel, bool adjusted) =>
            (adjusted || _ownsNativeOffset) && _native?.Owns(controller, channel) == true;

        internal bool TryPause(double chartMs)
        {
            if (_disposed)
                return false;
            _stretched?.Dispose();
            _stretched = null;
            _prepared = _scheduled = false;
            _native ??= ReplaySeekAudio.TryCapture(_custom);
            var result = _native?.Pause(chartMs) ?? ReplaySeekAudio.PauseResult.Pending;
            if (result == ReplaySeekAudio.PauseResult.Lost)
                throw new ReplaySeekAudio.ChannelLostException("Practice audio channel changed.");
            return result is ReplaySeekAudio.PauseResult.Paused or ReplaySeekAudio.PauseResult.SourceEnded;
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _stretched?.Dispose();
            _stretched = null;
            _native = null;
            _prepared = _scheduled = false;
        }
    }
}
