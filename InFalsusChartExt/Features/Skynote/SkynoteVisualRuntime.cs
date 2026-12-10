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
            internal SkynotePresentedPose Pose;
        }
        private static SkynotePlan _plan;
        private static int _generation = -1;
        private static IntPtr _track;
        private static IntPtr _parent;
        private static int _trackId, _parentId, _completedPass;
        private static readonly List<Group> Groups = new();
        private static readonly Dictionary<long, Visual> Assigned = new();
        private static readonly List<long> Dead = new();
        private static readonly Stack<Visual> Pool = new();
        private static int _serial;
        private static int _errors;
        private static int _cleanupErrors;
        private static bool _failed;

        internal static void Tick(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            try
            {
                SkynotePlan plan = SkynoteRuntime.CurrentPlan;
                if (plan == null || plan.Notes.Count == 0 || !SkynoteRuntime.IsVisualCurrent(plan))
                {
                    // Retire our complete ownership before any old object is touched again.
                    try { SkynoteHitEffectRuntime.ResetForChartSwitch(); }
                    finally { ResetForChartSwitch(); }
                    return;
                }
                SkynoteInput.ObserveGate();
                if (track == null || !BuildProfile.Supports(NativeCapability.VisualNotes)) { InvalidatePresentedPoses(); return; }
                if (!VisualTrackFrame.TryCapture(track, out var frame)) { InvalidatePresentedPoses(); return; }
                Transform parent = frame.NotesParent ?? frame.CameraParent;
                if (parent == null) { InvalidatePresentedPoses(); return; }
                // Both consumers use this post-TrackMove frame, including its parent.
                // A disabled skin must not prevent committed hit effects from updating.
                SkynoteHitEffectRuntime.Tick(plan, track, frame);
                if (_plan != plan || _generation != ChartExtState.ChartGeneration || _track != track.Pointer ||
                    _trackId != track.GetInstanceID() || _parent != parent.Pointer || _parentId != parent.GetInstanceID())
                    Prepare(plan, track, parent);
                InvalidatePresentedPoses();
                if (_failed) return;
                int serial = ++_serial;
                for (int g = 0; g < Groups.Count; g++)
                {
                    Group group = Groups[g];
                    double visualNow = IndependentVisualClock.VisualTimeMs(group.Id, frame.NowMs);
                    double range = Math.Max(frame.MaxLeadMs, frame.NoClipTailMs);
                    int first = LowerBound(group.Entries, visualNow - range);
                    int end = LowerBound(group.Entries, visualNow + frame.MaxLeadMs + 0.001);
                    if (first >= end) continue;
                    float groupAlpha = ChartExtState.GroupAlphaAt(group.Id, frame.NowMs);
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
                        Assigned.TryGetValue(note.SourceId, out var visual);
                        if (visual != null && !IsAlive(visual))
                        {
                            Assigned.Remove(note.SourceId);
                            Retire(visual);
                            visual = null;
                        }
                        if (visual == null)
                        {
                            while (Pool.Count > 0 && visual == null)
                            {
                                Visual candidate = Pool.Pop();
                                if (IsAlive(candidate)) visual = candidate;
                                else Retire(candidate);
                            }
                            visual ??= Create(parent, track.flickRightNotePrefab);
                            Assigned.Add(note.SourceId, visual);
                        }
                        visual.Seen = serial;
                        Transform transform = visual.Object.transform;
                        transform.localPosition = SkynoteVisualPose.LocalPosition(note, frame);
                        float noteAlpha = frame.Alpha(lead, note.NoClip);
                        visual.Skin.Update((float)note.Width,
                            groupAlpha == 1f ? noteAlpha : noteAlpha * groupAlpha);
                        visual.Object.SetActive(true);
                        if (!float.IsNaN(note.VisualY) && !VisualSpawnTiming.IsBoundsVisible(visual.Skin.Bounds))
                            visual.Object.SetActive(false);
                        visual.Pose = default;
                        if (visual.Object.activeSelf && noteAlpha > 0 &&
                            visual.Skin.TryPresentedPose(parent, out var pose))
                        {
                            pose.Bind(note, track, frame, serial, frame.NowMs);
                            visual.Pose = pose;
                        }
                    }
                }
                Dead.Clear();
                foreach (var pair in Assigned)
                    if (pair.Value.Seen != serial) Dead.Add(pair.Key);
                for (int i = 0; i < Dead.Count; i++)
                {
                    Visual visual = Assigned[Dead[i]];
                    Assigned.Remove(Dead[i]);
                    if (IsAlive(visual))
                    {
                        try
                        {
                            visual.Object.SetActive(false);
                            visual.Pose = default;
                            Pool.Push(visual);
                        }
                        catch { Retire(visual); throw; }
                    }
                    else Retire(visual);
                }
                _completedPass = serial;
            }
            catch (Exception error)
            {
                _failed = true;
                InvalidatePresentedPoses();
                // Keep owner identity and its failure latch; retry only after ownership changes.
                ReleaseVisuals();
                Report(error, false);
            }
        }

        internal static bool TryGetPresentedPose(SkynotePlan plan, SkynoteDescriptor note,
            Il2Cppifapp.Game.Scenes.Game.Track track, VisualTrackFrame frame, double nowMs,
            out SkynotePresentedPose pose)
        {
            pose = default;
            if (!ReferenceEquals(_plan, plan) || _completedPass == 0 || _failed ||
                _generation != ChartExtState.ChartGeneration || !Assigned.TryGetValue(note.SourceId, out var visual) ||
                visual.Seen != _completedPass || visual.Pose.Pass != _completedPass || !IsAlive(visual) ||
                !visual.Object.activeSelf || !double.IsFinite(visual.Pose.Clock) || visual.Pose.Clock > nowMs + .001 ||
                !visual.Pose.Matches(note, track, frame)) return false;
            pose = visual.Pose;
            return true;
        }

        internal static void InvalidatePresentedPoses() { _completedPass = 0; }

        private static void Prepare(SkynotePlan plan, Il2Cppifapp.Game.Scenes.Game.Track track, Transform parent)
        {
            ResetForChartSwitch();
            _plan = plan; _generation = ChartExtState.ChartGeneration; _track = track.Pointer;
            _trackId = track.GetInstanceID(); _parent = parent.Pointer; _parentId = parent.GetInstanceID();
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

        private static bool IsAlive(Visual visual) =>
            visual != null && visual.Object != null && visual.Skin != null && visual.Skin.IsAlive;

        private static void Report(Exception error, bool cleanup)
        {
            ref int count = ref (cleanup ? ref _cleanupErrors : ref _errors);
            if (count >= 5) return;
            count++;
            try
            {
                ChartExtMod.Log.Error((cleanup ? "[ChartExt] Skynote visual cleanup failed: " :
                    "[ChartExt] Skynote visual disabled: ") + error);
            }
            catch { /* A logging failure must not escape the native update callback. */ }
        }

        private static void Retire(Visual visual)
        {
            if (visual == null) return;
            try { visual.Skin?.Dispose(); }
            catch (Exception error) { Report(error, true); }
            finally { visual.Object = null; visual.Skin = null; visual.Pose = default; visual.Seen = 0; }
        }

        private static void ReleaseVisuals()
        {
            try
            {
                foreach (var visual in Assigned.Values) Retire(visual);
                foreach (var visual in Pool) Retire(visual);
            }
            finally
            {
                Assigned.Clear(); Pool.Clear(); Dead.Clear();
                InvalidatePresentedPoses();
            }
        }

        internal static void HideReplayOutput()
        {
            foreach (var visual in Assigned.Values)
                if (visual.Object != null) visual.Object.SetActive(false);
            InvalidatePresentedPoses();
        }

        internal static void ResetForChartSwitch()
        {
            try { ReleaseVisuals(); }
            finally
            {
                Groups.Clear();
                _plan = null; _track = _parent = IntPtr.Zero; _trackId = _parentId = _completedPass = 0;
                _generation = -1; _serial = 0; _failed = false;
            }
        }
    }
}
