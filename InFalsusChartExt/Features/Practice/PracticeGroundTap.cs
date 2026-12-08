using System;

namespace InFalsusChartExt
{
    /// <summary>Ordinary ground Tap resolution inside an independently owned attempt.</summary>
    internal readonly record struct PracticeGroundTap(long Id, int TimeMs, int FirstLane, int LastLane)
    {
        internal const int LaneCount = 6;
        internal int Side { get; init; }

        internal enum Judgment : byte
        {
            Pending,
            Miss,
            NearEarly,
            NearLate,
            ExactEarly,
            ExactLate,
            Shiny,
        }

        // The resolver receives the attempt's current press edges that have not been consumed.
        // The caller records a returned judgment once and removes any consumed lane.
        internal Judgment Resolve(double chartTimeMs, uint availableLanes, out int consumedLane)
        {
            consumedLane = -1;
            if (!double.IsFinite(chartTimeMs))
                return Judgment.Pending;

            double remaining = TimeMs - chartTimeMs;
            if (remaining > 150)
                return Judgment.Pending;

            for (int lane = FirstLane; lane <= LastLane; lane++)
            {
                if ((availableLanes & (1u << lane)) == 0)
                    continue;
                consumedLane = lane;
                break;
            }
            if (remaining < -100)
                return Judgment.Miss;
            if (consumedLane < 0)
                return Judgment.Pending;

            double distance = Math.Abs(remaining);
            if (distance <= 25)
                return Judgment.Shiny;
            if (distance <= 50)
                return remaining > 0 ? Judgment.ExactEarly : Judgment.ExactLate;
            if (distance <= 100)
                return remaining > 0 ? Judgment.NearEarly : Judgment.NearLate;
            return Judgment.Miss;
        }
    }
}
