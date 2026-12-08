using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>Consumes ground press edges at the private attempt's current chart time.</summary>
    internal sealed class PracticeGroundInput
    {
        private const double EarliestTapMs = 150;
        private const uint LaneMask = (1u << PracticeGroundTap.LaneCount) - 1;

        internal readonly record struct TapResult(long Id, PracticeGroundTap.Judgment Judgment, int Lane);

        private readonly record struct Candidate(PracticeGroundTap Tap, int SourceIndex);

        private sealed class SideCursor
        {
            internal readonly List<Candidate> Notes = new();
            internal bool[] Finished;
            internal int First;
        }

        private readonly SideCursor[] _sides = { new(), new(), new() };
        private readonly double _start;
        private readonly double _end;
        private double _lastTick = double.NegativeInfinity;

        internal PracticeGroundInput(PracticeAttemptChart chart, PracticeSelection selection)
        {
            _start = selection.SeekTimeMs;
            _end = selection.RangeEndMs;
            for (int i = 0; i < chart.NativeNoteCount; i++)
            {
                if (chart.TryGetTap(i, out var tap) && tap.Side is >= 1 and <= 3 &&
                    tap.TimeMs >= _start && tap.TimeMs < _end)
                    _sides[tap.Side - 1].Notes.Add(new Candidate(tap, i));
            }
            foreach (var side in _sides)
            {
                side.Notes.Sort((left, right) =>
                {
                    int order = left.Tap.TimeMs.CompareTo(right.Tap.TimeMs);
                    return order != 0 ? order : left.SourceIndex.CompareTo(right.SourceIndex);
                });
                side.Finished = new bool[side.Notes.Count];
            }
        }

        internal bool TryAdvance(double chartTimeMs, uint pressEdges, List<TapResult> results)
        {
            ArgumentNullException.ThrowIfNull(results);
            if (!double.IsFinite(chartTimeMs) || chartTimeMs < _start ||
                chartTimeMs < _lastTick || (pressEdges & ~LaneMask) != 0)
                return false;

            double time = Math.Min(chartTimeMs, _end);
            _lastTick = time;
            uint edges = time >= _end ? 0u : pressEdges;
            foreach (var side in _sides)
            {
                for (int i = side.First; i < side.Notes.Count; i++)
                {
                    var tap = side.Notes[i].Tap;
                    if (tap.TimeMs - time > EarliestTapMs)
                        break;
                    if (side.Finished[i])
                        continue;
                    var judgment = tap.Resolve(time, edges, out int lane);
                    if (judgment == PracticeGroundTap.Judgment.Pending)
                        continue;
                    side.Finished[i] = true;
                    if (lane >= 0)
                        edges &= ~(1u << lane);
                    results.Add(new TapResult(tap.Id, judgment, lane));
                }
                while (side.First < side.Finished.Length && side.Finished[side.First])
                    side.First++;
            }
            return true;
        }
    }
}
