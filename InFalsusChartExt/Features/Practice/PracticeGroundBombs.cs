using System;
using System.Collections.Generic;
using static InFalsusChartExt.PracticeGroundTap;

namespace InFalsusChartExt
{
    /// <summary>Ground mine settlement driven by a fresh edge into the mine's lane span.</summary>
    internal sealed class PracticeGroundBombs
    {
        private const double WindowMs = 100;
        private readonly record struct Mine(long Id, int Time, uint Lanes);
        private readonly List<Mine> _mines = new();
        private readonly List<Mine> _active = new();
        private int _next;

        internal PracticeGroundBombs(PracticeAttemptChart chart, PracticeSelection selection)
        {
            for (int i = 0; i < chart.NativeNoteCount; i++)
                if (chart.TryGetGroundBomb(i, out var note) &&
                    note.TimeMs >= selection.SeekTimeMs && note.TimeMs < selection.RangeEndMs)
                {
                    uint lanes = ((1u << (note.LastLane - note.FirstLane + 1)) - 1) << note.FirstLane;
                    _mines.Add(new Mine(note.Id, note.TimeMs, lanes));
                }
            _mines.Sort((a, b) => a.Time.CompareTo(b.Time));
        }

        internal void Advance(double time, uint edges, uint previousHeld,
            List<PracticeGroundInput.GroundResult> results)
        {
            while (_next < _mines.Count && _mines[_next].Time - time <= WindowMs)
                _active.Add(_mines[_next++]);

            int keep = 0;
            for (int i = 0; i < _active.Count; i++)
            {
                var mine = _active[i];
                bool hit = time <= mine.Time && (edges & mine.Lanes) != 0 &&
                    (previousHeld & mine.Lanes) == 0;
                if (hit || time >= mine.Time)
                    results.Add(new PracticeGroundInput.GroundResult(mine.Id,
                        hit ? Judgment.Miss : Judgment.Shiny, true));
                else
                    _active[keep++] = mine;
            }
            _active.RemoveRange(keep, _active.Count - keep);
        }
    }
}
