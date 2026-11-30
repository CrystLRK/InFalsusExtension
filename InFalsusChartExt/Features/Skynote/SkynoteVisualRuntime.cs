using System;
using System.Collections.Generic;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Owns all Skynote visuals, including noinput/noclip. No native prefab/pool edits.</summary>
    internal static class SkynoteVisualRuntime
    {
        private sealed class Group
        {
            internal int Id;
            internal readonly List<Entry> Entries = new();
        }
        private sealed class Entry
        {
            internal SkynoteDescriptor Note;
            internal double VisualTime;
        }
        private sealed class Visual
        {
            internal GameObject Object;
            internal SkynoteFlickSkin Skin;
            internal int Seen;
        }
        private static SkynotePlan _plan;
        private static int _generation = -1;
        private static IntPtr _track;
        private static readonly List<Group> Groups = new();
        private static readonly Dictionary<long, Visual> Assigned = new();
        private static readonly List<long> Dead = new();
        private static readonly Stack<Visual> Pool = new();
        private static int _serial;
        private static int _errors;
        private static bool _failed;

        internal static void Tick(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            SkynotePlan plan = SkynoteRuntime.CurrentPlan;
            if (plan != null && !SkynoteRuntime.IsVisualCurrent(plan))
            {
                foreach (var item in Assigned.Values) item.Object.SetActive(false);
                return;
            }
            if (plan == null || plan.Notes.Count == 0)
            {
                if (_plan != null) ResetForChartSwitch();
                return;
            }
            try
            {
                SkynoteInput.ObserveGate();
                if (track == null || !BuildProfile.Supports(NativeCapability.VisualNotes)) return;
                if (_plan != plan || _generation != ChartExtState.ChartGeneration || _track != track.Pointer)
                    Prepare(plan, track.Pointer);
                if (_failed || !VisualTrackFrame.TryCapture(track, out var frame)) return;
                int serial = ++_serial;
                for (int g = 0; g < Groups.Count; g++)
                {
                    Group group = Groups[g];
                    double visualNow = IndependentVisualClock.VisualTimeMs(group.Id, frame.NowMs);
                    double range = Math.Max(frame.MaxLeadMs, frame.NoClipTailMs);
                    int first = LowerBound(group.Entries, visualNow - range);
                    int end = LowerBound(group.Entries, visualNow + frame.MaxLeadMs + 0.001);
                    for (int i = first; i < end; i++)
                    {
                        Entry entry = group.Entries[i];
                        var note = entry.Note;
                        if (!note.NoClip && SceneControlRuntime.IsTimingGroupHidden(note.TimingGroup)) continue;
                        if (!note.NoInput && (SkynoteRuntime.IsSettled(note.NativeId) || frame.NowMs > note.TimeMs + 220.0)) continue;
                        if (note.NoInput && !note.NoClip && frame.NowMs > note.TimeMs) continue;
                        double lead = entry.VisualTime - visualNow;
                        if (lead > frame.MaxLeadMs || Math.Abs(lead) >
                            (note.NoClip ? range : frame.MaxLeadMs)) continue;
                        if (!Assigned.TryGetValue(note.SourceId, out var visual))
                        {
                            visual = Pool.Count > 0 ? Pool.Pop() : Create(frame.NotesParent ?? frame.CameraParent, track.flickRightNotePrefab);
                            Assigned.Add(note.SourceId, visual);
                        }
                        visual.Seen = serial;
                        Transform transform = visual.Object.transform;
                        float x = frame.RestPosition.x + ((float)note.Center - 0.5f) * frame.TrackWidth;
                        float y = float.IsNaN(note.VisualY) ? frame.RestPosition.y : frame.VisualYToWorld(note.VisualY);
                        ChartExtState.TimingGroupAngles.TryGetValue(note.TimingGroup, out var angle);
                        // Complete existing 3D Flick approach-offset rotation, scoped to this Skynote.
                        Vector3 offset = new Vector3(0, 0, (float)frame.Distance(lead));
                        float ax = (angle?.AngleX ?? 0) / 10f * Mathf.Deg2Rad;
                        float ay = (angle?.AngleY ?? 0) / 10f * Mathf.Deg2Rad;
                        if (ax != 0) offset = new Vector3(offset.x, offset.y * Mathf.Cos(ax) + offset.z * Mathf.Sin(ax),
                            -offset.y * Mathf.Sin(ax) + offset.z * Mathf.Cos(ax));
                        if (ay != 0) offset = new Vector3(offset.x * Mathf.Cos(ay) - offset.z * Mathf.Sin(ay), offset.y,
                            offset.x * Mathf.Sin(ay) + offset.z * Mathf.Cos(ay));
                        transform.localPosition = new Vector3(x, y, frame.RestPosition.z) + offset;
                        visual.Skin.Update((float)note.Width, frame.Alpha(lead, note.NoClip));
                        visual.Object.SetActive(true);
                        if (!float.IsNaN(note.VisualY) && !VisualSpawnTiming.IsBoundsVisible(visual.Skin.Bounds))
                            visual.Object.SetActive(false);
                    }
                }
                Dead.Clear();
                foreach (var pair in Assigned)
                    if (pair.Value.Seen != serial) Dead.Add(pair.Key);
                for (int i = 0; i < Dead.Count; i++)
                {
                    Visual visual = Assigned[Dead[i]];
                    Assigned.Remove(Dead[i]);
                    visual.Object.SetActive(false);
                    Pool.Push(visual);
                }
            }
            catch (Exception error)
            {
                _failed = true;
                foreach (var visual in Assigned.Values) visual.Object.SetActive(false);
                if (_errors++ < 5) ChartExtMod.Log.Error("[ChartExt] Skynote visual disabled: " + error);
            }
        }

        private static void Prepare(SkynotePlan plan, IntPtr track)
        {
            ResetForChartSwitch();
            _plan = plan; _generation = ChartExtState.ChartGeneration; _track = track;
            var groups = new Dictionary<int, Group>();
            foreach (var note in plan.Notes)
            {
                if (!groups.TryGetValue(note.TimingGroup, out var group))
                {
                    group = new Group { Id = note.TimingGroup };
                    groups.Add(group.Id, group); Groups.Add(group);
                }
                group.Entries.Add(new Entry { Note = note,
                    VisualTime = IndependentVisualClock.VisualTimeMs(note.TimingGroup, note.TimeMs) });
            }
            foreach (var group in Groups) group.Entries.Sort((a, b) => a.VisualTime.CompareTo(b.VisualTime));
        }

        private static int LowerBound(List<Entry> values, double time)
        {
            int low = 0, high = values.Count;
            while (low < high)
            {
                int middle = low + (high - low) / 2;
                if (values[middle].VisualTime < time) low = middle + 1; else high = middle;
            }
            return low;
        }

        private static Visual Create(Transform parent, GameObject template)
        {
            var skin = new SkynoteFlickSkin(template, parent);
            return new Visual { Object = skin.Object, Skin = skin };
        }

        internal static void ResetForChartSwitch()
        {
            foreach (var visual in Assigned.Values) visual.Skin?.Dispose();
            foreach (var visual in Pool) visual.Skin?.Dispose();
            Assigned.Clear(); Pool.Clear(); Dead.Clear(); Groups.Clear();
            _plan = null; _track = IntPtr.Zero; _generation = -1; _serial = 0; _failed = false;
        }
    }
}
