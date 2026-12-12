using System;

namespace InFalsusChartExt
{
    /// <summary>
    /// Shared timing-group scroll motion for independent continuous visuals.
    /// The values remain in the note's own W(t) domain; callers apply the
    /// current Track depth scale when converting them to world coordinates.
    /// </summary>
    internal struct ContinuousVisualMotion
    {
        internal double VisualNowMs;
        internal double VisualStartMs;
        internal double VisualEndMs;
        internal double LeadMs;
        internal double DurationMs;
        internal double Progress;
        internal double AuthoredProgress;

        internal bool HasVisualSpan =>
            Math.Abs(DurationMs) >= 1e-9;
    }

    internal static class ContinuousVisualTiming
    {
        internal static bool TryResolve(
            int timingGroup,
            double nowMs,
            double startMs,
            double endMs,
            out ContinuousVisualMotion motion)
        {
            motion = default;
            double visualNow = IndependentVisualClock.VisualTimeMs(
                timingGroup, nowMs);
            double visualStart = IndependentVisualClock.VisualTimeMs(
                timingGroup, startMs);
            double visualEnd = IndependentVisualClock.VisualTimeMs(
                timingGroup, endMs);
            return TryResolveAt(nowMs, startMs, endMs, visualNow, visualStart, visualEnd, out motion);
        }

        internal static bool TryResolveAt(double nowMs, double startMs, double endMs,
            double visualNow, double visualStart, double visualEnd, out ContinuousVisualMotion motion)
        {
            motion = default;
            if (double.IsNaN(visualNow) ||
                double.IsNaN(visualStart) ||
                double.IsNaN(visualEnd))
                return false;

            double duration = visualEnd - visualStart;
            motion = new ContinuousVisualMotion
            {
                VisualNowMs = visualNow,
                VisualStartMs = visualStart,
                VisualEndMs = visualEnd,
                LeadMs = visualStart - visualNow,
                DurationMs = duration,
                Progress = Math.Abs(duration) < 1e-9
                    ? 0.0
                    : Math.Max(0.0, Math.Min(
                        1.0,
                        (visualNow - visualStart) / duration)),
                AuthoredProgress = endMs <= startMs
                    ? 0.0
                    : Math.Max(0.0, Math.Min(
                        1.0,
                        (nowMs - startMs) / (endMs - startMs))),
            };
            return true;
        }
    }
}
