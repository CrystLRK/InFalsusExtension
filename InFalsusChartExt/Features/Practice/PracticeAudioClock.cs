using System;

namespace InFalsusChartExt
{
    // Maps the owned audio device clock to the authored chart clock. The
    // captured source marker is audible only after the measured DSP delay.
    internal struct PracticeAudioClock
    {
        private bool _valid;
        private long _audibleFrame;
        private long _lastFrame;
        private double _chartTimeMs;
        private double _chartMsPerFrame;

        internal static bool TryCreate(double chartTimeMs, long sourceFrame,
            int delayFrames, int sampleRate, double playbackRate, out PracticeAudioClock clock)
        {
            clock = default;
            if (!double.IsFinite(chartTimeMs) || sourceFrame < 0 || delayFrames < 0 ||
                sourceFrame > long.MaxValue - delayFrames || sampleRate <= 0 ||
                !double.IsFinite(playbackRate) || playbackRate <= 0)
                return false;

            double msPerFrame = playbackRate * (1000.0 / sampleRate);
            if (!double.IsFinite(msPerFrame) || msPerFrame <= 0)
                return false;

            clock = new PracticeAudioClock
            {
                _valid = true,
                _audibleFrame = sourceFrame + delayFrames,
                _lastFrame = sourceFrame,
                _chartTimeMs = chartTimeMs,
                _chartMsPerFrame = msPerFrame
            };
            return true;
        }

        internal static PracticeAudioClock Frozen(double chartTimeMs, long outputFrame)
            => new PracticeAudioClock
            {
                _valid = true,
                _audibleFrame = outputFrame,
                _lastFrame = outputFrame,
                _chartTimeMs = chartTimeMs
            };

        internal bool TryRead(long outputFrame, out double chartTimeMs)
        {
            chartTimeMs = default;
            if (!_valid || outputFrame < _lastFrame)
                return false;

            _lastFrame = outputFrame;
            if (outputFrame < _audibleFrame)
                return false;
            double current = _chartTimeMs + (outputFrame - _audibleFrame) * _chartMsPerFrame;
            if (!double.IsFinite(current))
                return false;
            chartTimeMs = current;
            return true;
        }
    }
}
