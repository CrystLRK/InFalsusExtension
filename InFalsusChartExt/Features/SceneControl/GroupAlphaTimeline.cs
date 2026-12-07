using System;
using System.Collections.Generic;
using System.Linq;

namespace InFalsusChartExt
{
    internal readonly record struct GroupAlphaEvent(
        int TimeMs, int GroupId, int DurationMs, byte Alpha, int SourceOrder);

    /// <summary>Chart-owned alpha sampled in authored milliseconds.</summary>
    internal sealed class GroupAlphaTimeline
    {
        private readonly Dictionary<int, List<Keyframe>> _groups = new();

        internal GroupAlphaTimeline(IEnumerable<GroupAlphaEvent> events)
        {
            foreach (GroupAlphaEvent entry in events
                .OrderBy(item => item.TimeMs)
                .ThenBy(item => item.SourceOrder))
            {
                if (!_groups.TryGetValue(entry.GroupId, out List<Keyframe> frames))
                {
                    frames = new List<Keyframe>();
                    _groups.Add(entry.GroupId, frames);
                }

                float current = frames.Count == 0 ? 1f : frames[^1].At(entry.TimeMs);
                frames.Add(new Keyframe(
                    entry.TimeMs, current, entry.Alpha / 255f, entry.DurationMs));
            }
        }

        internal float Evaluate(int groupId, double authoredMs)
        {
            if (!double.IsFinite(authoredMs) ||
                !_groups.TryGetValue(groupId, out List<Keyframe> frames))
                return 1f;

            int lo = 0;
            int hi = frames.Count;
            while (lo < hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                if (frames[mid].TimeMs <= authoredMs)
                    lo = mid + 1;
                else
                    hi = mid;
            }

            return lo == 0 ? 1f : frames[lo - 1].At(authoredMs);
        }

        private readonly record struct Keyframe(
            int TimeMs, float Start, float Target, int DurationMs)
        {
            internal float At(double authoredMs)
            {
                double elapsed = authoredMs - TimeMs;
                if (DurationMs <= 0 || elapsed >= DurationMs)
                    return Target;

                float fraction = (float)(elapsed / DurationMs);
                return Start + (Target - Start) * fraction;
            }
        }
    }
}
