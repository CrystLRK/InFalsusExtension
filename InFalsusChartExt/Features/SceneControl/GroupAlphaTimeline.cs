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

        internal static bool TryReadControl(Icp1Codec.Note note, int sourceOrder,
            out ChartExtState.SceneControlEntry entry)
        {
            entry = null;
            if (note.StartMs > int.MaxValue || note.EndMs != 0 ||
                !ChartExtState.IsSceneControlGroupTarget(note.Group) ||
                !note.TryGetScaledPair(0, out int alpha, out int alphaDenominator) ||
                (uint)alpha > 255 || alphaDenominator != 255 ||
                !note.TryGetScaledPair(1, out int duration, out int durationDenominator) ||
                duration < 0 || durationDenominator != 1 ||
                !note.TryGetScaledPair(2, out int unused2, out int unusedDenominator2) ||
                unused2 != 0 || unusedDenominator2 != 1 ||
                !note.TryGetScaledPair(3, out int unused3, out int unusedDenominator3) ||
                unused3 != 0 || unusedDenominator3 != 1)
                return false;
            entry = new ChartExtState.SceneControlEntry
            {
                Mode = ChartExtState.SceneGroupAlpha,
                TimeMs = (int)note.StartMs,
                GroupId = (int)note.Group,
                DurationMs = duration,
                Value = alpha,
                SourceOrder = sourceOrder,
            };
            return true;
        }

        internal static GroupAlphaTimeline FromControls(List<ChartExtState.SceneControlEntry> controls)
        {
            List<GroupAlphaEvent> events = null;
            foreach (ChartExtState.SceneControlEntry control in controls)
                if (control.Mode == ChartExtState.SceneGroupAlpha &&
                    ChartExtState.IsSceneControlGroupTarget(control.GroupId))
                    (events ??= new List<GroupAlphaEvent>()).Add(new GroupAlphaEvent(
                        control.TimeMs, control.GroupId, control.DurationMs, (byte)control.Value, control.SourceOrder));
            return events == null ? null : new GroupAlphaTimeline(events);
        }

        internal GroupAlphaTimeline(IEnumerable<GroupAlphaEvent> events)
        {
            foreach (GroupAlphaEvent entry in events
                .Where(item => ChartExtState.IsSceneControlGroupTarget(item.GroupId))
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

        internal bool HasTarget(int groupId) => _groups.ContainsKey(groupId);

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
