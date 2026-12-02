using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>Authored time rows with an exact piecewise-linear signed W map.</summary>
    internal sealed class ContinuousVisualPath
    {
        internal readonly double StartMs, EndMs;
        internal readonly double[] Times, Wind;
        internal readonly double Minimum, Maximum;
        internal int Count => Times.Length;

        internal static ContinuousVisualPath ForGroup(int group, double start, double end)
        {
            var knots = new List<double>();
            TimingGroupRuntime.AppendVisualBreakpoints(group, start, end, knots);
            return new ContinuousVisualPath(start, end,
                t => IndependentVisualClock.VisualTimeMs(group, t), knots);
        }

        internal ContinuousVisualPath(double start, double end, Func<double, double> clock,
            IReadOnlyList<double> breakpoints)
        {
            if (!double.IsFinite(start) || !double.IsFinite(end) || end < start)
                throw new ArgumentException("Invalid authored continuous interval");
            StartMs = start;
            EndMs = end;
            // Match the native five-ms shape tessellation, including its final
            // subdivision. Speed discontinuities are additional exact rows.
            int divisions = checked((int)Math.Floor((end - start) / 5.0) + 1);
            if (divisions > 131072)
                throw new ArgumentException("Continuous geometry exceeds the row budget");
            var times = new List<double>(divisions + breakpoints.Count + 1);
            for (int i = 0; i <= divisions; i++)
                times.Add(start + (end - start) * i / divisions);
            for (int i = 0; i < breakpoints.Count; i++)
                if (breakpoints[i] > start && breakpoints[i] < end) times.Add(breakpoints[i]);
            times.Sort();
            int count = 0;
            for (int i = 0; i < times.Count; i++)
                if (count == 0 || times[i] != times[count - 1]) times[count++] = times[i];
            Times = new double[count];
            Wind = new double[count];
            double minimum = double.PositiveInfinity, maximum = double.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                Times[i] = times[i];
                double value = clock(times[i]);
                if (!double.IsFinite(value)) throw new ArgumentException("Non-finite continuous clock");
                Wind[i] = value;
                minimum = Math.Min(minimum, value);
                maximum = Math.Max(maximum, value);
            }
            Minimum = minimum;
            Maximum = maximum;
        }

        internal double ProgressAt(double authoredMs) => EndMs <= StartMs ? 0.0 :
            Math.Clamp((authoredMs - StartMs) / (EndMs - StartMs), 0.0, 1.0);

        internal int FirstRowAfter(double time)
        {
            int low = 0, high = Count;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (Times[middle] <= time) low = middle + 1;
                else high = middle;
            }
            return low;
        }

        internal double WindAt(double time)
        {
            if (time <= StartMs) return Wind[0];
            if (time >= EndMs) return Wind[Count - 1];
            int next = FirstRowAfter(time);
            double u = (time - Times[next - 1]) / (Times[next] - Times[next - 1]);
            return Wind[next - 1] + (Wind[next] - Wind[next - 1]) * u;
        }

        internal bool Intersects(double visualNow, double rear, double lead) =>
            Maximum - visualNow >= -rear && Minimum - visualNow <= lead;
    }
}
