using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>
    /// Immutable centered interval trees, one per visual clock. Authored list
    /// order is deliberately irrelevant. Query buffers belong to the caller.
    /// </summary>
    internal sealed class SkyVisualWindowIndex
    {
        internal readonly struct Window
        {
            internal readonly int MemberIndex;
            internal readonly int Clock;
            internal readonly double Start;
            internal readonly double End;

            internal Window(int memberIndex, int clock, double start, double end)
            {
                MemberIndex = memberIndex;
                Clock = clock;
                Start = start;
                End = end;
            }
        }

        private sealed class Node
        {
            internal double Center;
            internal Window[] ByStart;
            internal Window[] ByEnd;
            internal Node Left;
            internal Node Right;
        }

        private readonly int[] _clocks;
        private readonly Node[] _roots;

        internal int ClockCount => _clocks.Length;
        internal int ClockAt(int index) => _clocks[index];

        internal SkyVisualWindowIndex(List<Window> windows)
        {
            var buckets = new SortedDictionary<int, List<Window>>();
            foreach (Window window in windows)
            {
                if (!double.IsFinite(window.Start) ||
                    !double.IsFinite(window.End) || window.End <= window.Start)
                    throw new ArgumentException("Sky visual window is invalid");
                if (!buckets.TryGetValue(window.Clock, out List<Window> bucket))
                    buckets.Add(window.Clock, bucket = new List<Window>());
                bucket.Add(window);
            }
            _clocks = new int[buckets.Count];
            _roots = new Node[buckets.Count];
            int i = 0;
            foreach (var bucket in buckets)
            {
                _clocks[i] = bucket.Key;
                bucket.Value.Sort((a, b) => Midpoint(a).CompareTo(Midpoint(b)));
                _roots[i++] = Build(bucket.Value);
            }
        }

        // Avoid overflow when both finite endpoints have very large magnitude.
        private static double Midpoint(Window value) =>
            value.Start * 0.5 + value.End * 0.5;

        private static Node Build(List<Window> sorted)
        {
            if (sorted.Count == 0) return null;
            double center = Midpoint(sorted[sorted.Count / 2]);
            var left = new List<Window>();
            var right = new List<Window>();
            var overlap = new List<Window>();
            foreach (Window window in sorted)
            {
                if (window.End <= center) left.Add(window);
                else if (window.Start > center) right.Add(window);
                else overlap.Add(window);
            }
            // Rounding may put the midpoint at End for adjacent doubles.
            // Choosing Start of the median interval guarantees progress.
            if (overlap.Count == 0)
            {
                center = sorted[sorted.Count / 2].Start;
                left.Clear();
                right.Clear();
                foreach (Window window in sorted)
                {
                    if (window.End <= center) left.Add(window);
                    else if (window.Start > center) right.Add(window);
                    else overlap.Add(window);
                }
            }
            Window[] byStart = overlap.ToArray();
            Window[] byEnd = overlap.ToArray();
            Array.Sort(byStart, (a, b) => a.Start.CompareTo(b.Start));
            Array.Sort(byEnd, (a, b) => b.End.CompareTo(a.End));
            return new Node
            {
                Center = center,
                ByStart = byStart,
                ByEnd = byEnd,
                Left = Build(left),
                Right = Build(right),
            };
        }

        internal void Query(int clockIndex, double now, double lead,
            double retain, List<int> output)
        {
            if (!double.IsFinite(now) || !double.IsFinite(lead) ||
                !double.IsFinite(retain) || lead < 0.0 || retain < 0.0)
                return;
            Query(_roots[clockIndex], now - retain, now + lead, output);
        }

        private static void Query(Node node, double lower, double upper,
            List<int> output)
        {
            if (node == null) return;
            if (upper < node.Center)
            {
                foreach (Window window in node.ByStart)
                {
                    if (window.Start > upper) break;
                    output.Add(window.MemberIndex);
                }
                Query(node.Left, lower, upper, output);
            }
            else if (lower >= node.Center)
            {
                foreach (Window window in node.ByEnd)
                {
                    if (window.End <= lower) break;
                    output.Add(window.MemberIndex);
                }
                Query(node.Right, lower, upper, output);
            }
            else
            {
                foreach (Window window in node.ByStart)
                    output.Add(window.MemberIndex);
                Query(node.Left, lower, upper, output);
                Query(node.Right, lower, upper, output);
            }
        }
    }
}
