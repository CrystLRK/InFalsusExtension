using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>Consumes ground press edges and Hold points in one private attempt.</summary>
    internal sealed class PracticeGroundInput
    {
        private const double EarliestTapMs = 150;
        private const uint LaneMask = (1u << PracticeGroundTap.LaneCount) - 1;

        internal readonly record struct GroundResult(long Id, PracticeGroundTap.Judgment Judgment, bool RetireVisual);

        private sealed class Candidate(PracticeGroundTap head, int sourceIndex, PracticeGroundHold hold)
        {
            internal readonly PracticeGroundTap Head = head;
            internal readonly int SourceIndex = sourceIndex;
            internal readonly PracticeGroundHold Hold = hold;

            internal bool HeadComplete;
            internal bool FinishedAt(double time) =>
                HeadComplete && (Hold == null || !Hold.HasPoint && time >= Hold.TailMs);
        }

        private sealed class SideCursor
        {
            internal readonly List<Candidate> Notes = new();
            internal readonly List<Candidate> Active = new();
            internal int Next;
        }

        private readonly SideCursor[] _sides = { new(), new(), new() };
        private readonly double _start;
        private readonly double _end;
        private readonly HashSet<long> _activeHolds = new();
        private readonly double[] _releasedAt = new double[PracticeGroundTap.LaneCount];
        private uint _previousHeld;
        private double _lastTick = double.NegativeInfinity;
        private readonly PracticeGroundBombs _bombs;

        internal PracticeGroundInput(PracticeAttemptChart chart, PracticeSelection selection)
        {
            _start = selection.SeekTimeMs;
            _end = selection.RangeEndMs;
            _bombs = new PracticeGroundBombs(chart, selection);
            Array.Fill(_releasedAt, double.NegativeInfinity);
            for (int i = 0; i < chart.NativeNoteCount; i++)
            {
                if (chart.TryGetTap(i, out var tap) && tap.TimeMs >= _start && tap.TimeMs < _end)
                    _sides[tap.Side - 1].Notes.Add(new Candidate(tap, i, null));
                else if (chart.TryGetGroundHold(i, out var head, out var timing))
                    _sides[head.Side - 1].Notes.Add(new Candidate(head, i, new PracticeGroundHold(timing, _end)));
            }
            foreach (var side in _sides)
            {
                side.Notes.Sort((left, right) =>
                {
                    int order = left.Head.TimeMs.CompareTo(right.Head.TimeMs);
                    return order != 0 ? order : left.SourceIndex.CompareTo(right.SourceIndex);
                });
            }
        }

        internal bool IsHoldActive(long id) => _activeHolds.Contains(id);

        internal bool TryAdvance(double chartTimeMs, uint pressEdges, uint held, uint released,
            List<GroundResult> results, ReadOnlySpan<double> recordedReleasedAt = default)
        {
            ArgumentNullException.ThrowIfNull(results);
            if (!recordedReleasedAt.IsEmpty && recordedReleasedAt.Length != _releasedAt.Length)
                return false;
            if (!double.IsFinite(chartTimeMs) || chartTimeMs < _start ||
                chartTimeMs < _lastTick || ((pressEdges | held | released) & ~LaneMask) != 0)
                return false;

            double time = Math.Min(chartTimeMs, _end);
            _lastTick = time;
            uint edges = time >= _end ? 0u : pressEdges;
            _bombs.Advance(time, edges, _previousHeld, results);
            released |= _previousHeld & ~held;
            _previousHeld = held;
            if (recordedReleasedAt.IsEmpty)
            {
                for (int lane = 0; lane < _releasedAt.Length; lane++)
                    if ((released & (1u << lane)) != 0)
                        _releasedAt[lane] = time;
            }
            else
                recordedReleasedAt.CopyTo(_releasedAt);

            _activeHolds.Clear();
            foreach (var side in _sides)
            {
                while (side.Next < side.Notes.Count && side.Notes[side.Next].Head.TimeMs - time <= EarliestTapMs)
                    side.Active.Add(side.Notes[side.Next++]);

                int remaining = 0;
                for (int i = 0; i < side.Active.Count; i++)
                {
                    var candidate = side.Active[i];
                    var head = candidate.Head;
                    if (!candidate.HeadComplete)
                    {
                        var judgment = head.Resolve(time, edges, out int lane);
                        if (judgment != PracticeGroundTap.Judgment.Pending)
                        {
                            candidate.HeadComplete = true;
                            if (lane >= 0)
                                edges &= ~(1u << lane);
                            results.Add(new GroundResult(head.Id, judgment, candidate.Hold == null));
                        }
                    }
                    if (candidate.Hold != null)
                    {
                        uint lanes = LaneMask >> (PracticeGroundTap.LaneCount - head.LastLane - 1);
                        lanes &= LaneMask << head.FirstLane;
                        if (candidate.Hold.UpdateActive(time, candidate.HeadComplete, held & lanes))
                            _activeHolds.Add(head.Id);
                        while (candidate.Hold.Resolve(time, head.FirstLane, head.LastLane, held,
                            _releasedAt, out var body))
                            results.Add(new GroundResult(head.Id, body, false));
                    }
                    if (!candidate.FinishedAt(time))
                        side.Active[remaining++] = candidate;
                }
                side.Active.RemoveRange(remaining, side.Active.Count - remaining);
            }
            return true;
        }
    }
}
