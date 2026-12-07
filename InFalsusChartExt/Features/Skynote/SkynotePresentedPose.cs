using System;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Value-only source-plane pose. Plan ownership stays in the caller's envelope.</summary>
    internal struct SkynotePresentedPose
    {
        internal Vector3 Center, RootScale, BackingScale;
        internal Quaternion RootRotation, BackingRotation;
        internal float Height;
        internal long SourceId, NativeId;
        internal IntPtr TrackPointer, ParentPointer;
        internal int Generation, TrackId, ParentId, Pass;
        internal double Clock;

        internal bool IsValid => Finite(Center) && Finite(RootScale) && Finite(BackingScale) &&
            Finite(RootRotation) && Finite(BackingRotation) && float.IsFinite(Height) && Height > 0 &&
            RootScale.x != 0 && RootScale.y != 0 && RootScale.z != 0 &&
            BackingScale.x != 0 && BackingScale.y != 0 && BackingScale.z != 0;

        internal void Bind(SkynoteDescriptor note, Il2Cppifapp.Game.Scenes.Game.Track track,
            VisualTrackFrame frame, int pass, double clock)
        {
            Transform parent = frame.NotesParent ?? frame.CameraParent;
            SourceId = note.SourceId; NativeId = note.NativeId;
            Generation = ChartExtState.ChartGeneration;
            TrackPointer = track.Pointer; TrackId = track.GetInstanceID();
            ParentPointer = parent.Pointer; ParentId = parent.GetInstanceID();
            Pass = pass; Clock = clock;
        }

        internal bool Matches(SkynoteDescriptor note, Il2Cppifapp.Game.Scenes.Game.Track track,
            VisualTrackFrame frame)
        {
            Transform parent = frame.NotesParent ?? frame.CameraParent;
            return IsValid && parent != null && track != null &&
                SourceId == note.SourceId && NativeId == note.NativeId &&
                Generation == ChartExtState.ChartGeneration && TrackPointer == track.Pointer &&
                TrackId == track.GetInstanceID() && ParentPointer == parent.Pointer && ParentId == parent.GetInstanceID();
        }

        private static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
        private static bool Finite(Quaternion q) => float.IsFinite(q.x) && float.IsFinite(q.y) &&
            float.IsFinite(q.z) && float.IsFinite(q.w) && q.x*q.x + q.y*q.y + q.z*q.z + q.w*q.w > 1e-12f;
    }
}
