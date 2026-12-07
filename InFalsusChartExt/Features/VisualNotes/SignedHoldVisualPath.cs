using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>
    /// Absolute travelled distance is only the native mesh parameter; actual
    /// positions always use the signed W path, including internal reversals.
    /// </summary>
    internal sealed class SignedHoldVisualPath
    {
        internal readonly ContinuousVisualPath Path;
        internal readonly double[] Arc, Bends;
        internal readonly int[] Directions;
        internal double Length => Arc[Arc.Length - 1];
        internal SignedHoldVisualPath(ContinuousVisualPath path)
        {
            Path = path;
            Arc = new double[path.Count];
            var bends = new List<double>(); var directions = new List<int>();
            int direction = 0;
            for (int i = 1; i < path.Count; i++)
            {
                double delta = path.Wind[i] - path.Wind[i - 1];
                Arc[i] = Arc[i - 1] + Math.Abs(delta);
                if (!double.IsFinite(Arc[i])) throw new ArgumentException("Non-finite Hold travelled distance");
                int sign = Math.Sign(delta);
                if (sign == 0) continue;
                if (direction == 0) directions.Add(sign);
                else if (sign != direction) { bends.Add(Arc[i - 1]); directions.Add(sign); }
                direction = sign;
            }
            if (directions.Count == 0) directions.Add(1);
            Bends = bends.ToArray(); Directions = directions.ToArray();
        }
        internal double ConsumedAt(double authoredMs)
        {
            if (authoredMs <= Path.StartMs) return 0;
            if (authoredMs >= Path.EndMs) return Length;
            int next = Path.FirstRowAfter(authoredMs);
            double u = (authoredMs - Path.Times[next - 1]) / (Path.Times[next] - Path.Times[next - 1]);
            return Arc[next - 1] + (Arc[next] - Arc[next - 1]) * u;
        }
        internal double WarpDistance(double meshDistance, double scale)
        {
            double factor = Math.Abs(scale);
            // Preserve the native short-Hold head while a completely stopped
            // path has zero physical body length; authored ownership still
            // ends at the tail. This is not an endpoint-length fallback.
            if (Length <= 1e-12 || factor <= 1e-20) return meshDistance;
            double arc = meshDistance / factor;
            if (arc <= 0) return scale * Directions[0] * arc;
            if (arc >= Length) return scale * (Path.Wind[Path.Count - 1] - Path.Wind[0] + Directions[Directions.Length - 1] * (arc - Length));
            int low = 0, high = Arc.Length;
            while (low < high) { int middle = low + (high - low) / 2; if (Arc[middle] <= arc) low = middle + 1; else high = middle; }
            int next = low;
            double u = (arc - Arc[next - 1]) / (Arc[next] - Arc[next - 1]);
            return scale * (Path.Wind[next - 1] - Path.Wind[0] + (Path.Wind[next] - Path.Wind[next - 1]) * u);
        }
    }
}
