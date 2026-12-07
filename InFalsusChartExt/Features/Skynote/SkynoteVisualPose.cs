using System;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>One position calculation for owned Skynote meshes and committed-hit effects.</summary>
    internal static class SkynoteVisualPose
    {
        private static int _prefabId;
        private static Quaternion _rootRotation, _backingRotation;
        private static Vector3 _rootScale, _backingScale;
        private static float _height;
        internal static int Layer { get; private set; }
        internal static int Queue { get; private set; }

        internal static Vector3 LocalPosition(SkynoteDescriptor note, VisualTrackFrame frame)
        {
            double lead = IndependentVisualClock.VisualTimeMs(note.TimingGroup, note.TimeMs) -
                IndependentVisualClock.VisualTimeMs(note.TimingGroup, frame.NowMs);
            float x = frame.RestPosition.x + ((float)note.Center - .5f) * frame.TrackWidth;
            float y = float.IsNaN(note.VisualY) ? frame.RestPosition.y : frame.VisualYToWorld(note.VisualY);
            ChartExtState.TimingGroupAngles.TryGetValue(note.TimingGroup, out var angle);
            Vector3 offset = new Vector3(0, 0, (float)frame.Distance(lead));
            float ax = (angle?.AngleX ?? 0) / 10f * Mathf.Deg2Rad;
            float ay = (angle?.AngleY ?? 0) / 10f * Mathf.Deg2Rad;
            if (ax != 0) offset = new Vector3(offset.x, offset.y * Mathf.Cos(ax) + offset.z * Mathf.Sin(ax),
                -offset.y * Mathf.Sin(ax) + offset.z * Mathf.Cos(ax));
            if (ay != 0) offset = new Vector3(offset.x * Mathf.Cos(ay) - offset.z * Mathf.Sin(ay), offset.y,
                offset.x * Mathf.Sin(ay) + offset.z * Mathf.Cos(ay));
            return new Vector3(x, y, frame.RestPosition.z) + offset;
        }

        internal static bool TryWorld(SkynoteDescriptor note, VisualTrackFrame frame, GameObject prefab,
            out Vector3 position, out Quaternion rotation, out float height)
        {
            position = default; rotation = Quaternion.identity; height = 0;
            Transform parent = frame.NotesParent ?? frame.CameraParent;
            if (parent == null || !TryTemplate(prefab, out _)) return false;
            Vector3 up = parent.TransformVector(_rootRotation * Vector3.Scale(_rootScale,
                _backingRotation * Vector3.Scale(_backingScale, Vector3.up)));
            Vector3 right = parent.TransformVector(_rootRotation * Vector3.Scale(_rootScale,
                _backingRotation * Vector3.Scale(_backingScale, Vector3.right)));
            Vector3 normal = Vector3.Cross(right, up);
            if (up.sqrMagnitude < 1e-12f || normal.sqrMagnitude < 1e-12f) return false;
            position = parent.TransformPoint(LocalPosition(note, frame));
            rotation = Quaternion.LookRotation(normal.normalized, up.normalized);
            height = _height * up.magnitude;
            return float.IsFinite(position.x) && float.IsFinite(position.y) && float.IsFinite(position.z) &&
                float.IsFinite(height) && height > 0;
        }

        // The judgment cross-section is the track-local X/Y plane, independent of flight.
        internal static bool TryAtJudgment(SkynoteDescriptor note, VisualTrackFrame frame,
            GameObject prefab, out SkynotePresentedPose pose)
        {
            if (note == null || !TryTemplate(prefab, out pose)) { pose = default; return false; }
            float x = frame.RestPosition.x + ((float)note.Center - .5f) * frame.TrackWidth;
            float y = float.IsNaN(note.VisualY) ? frame.RestPosition.y : frame.VisualYToWorld(note.VisualY);
            pose.Center = new Vector3(x, y, frame.RestPosition.z);
            return pose.IsValid;
        }

        internal static bool TryAtHit(SkynoteDescriptor note, VisualTrackFrame frame, GameObject prefab,
            double hitMs, out SkynotePresentedPose pose)
        {
            if (!double.IsFinite(hitMs) || !TryTemplate(prefab, out pose)) { pose = default; return false; }
            // Only the no-visible-snapshot branch computes flight, at event registration.
            frame.NowMs = hitMs;
            pose.Center = LocalPosition(note, frame);
            return pose.IsValid;
        }

        internal static bool TryTemplate(GameObject prefab, out SkynotePresentedPose pose)
        {
            pose = default;
            if (prefab == null) return false;
            int id = prefab.GetInstanceID();
            if (_prefabId != id)
            {
                var source = prefab.GetComponent<IFCEFlickNoteV3>();
                if (source == null || source.backingMesh == null || source.backingMeshRenderer == null) return false;
                Transform backing = source.backingMesh.transform;
                if (backing.parent == null || backing.parent.Pointer != prefab.transform.Pointer) return false;
                var mesh = source.backingMesh.sharedMesh;
                if (mesh == null) return false;
                var vertices = mesh.vertices;
                if (vertices == null || vertices.Length != 4) return false;
                float bottom = vertices[0].y, top = bottom;
                for (int i = 0; i < 4; i++) { bottom = Math.Min(bottom, vertices[i].y); top = Math.Max(top, vertices[i].y); }
                if (!(top > bottom)) return false;
                _rootRotation = prefab.transform.localRotation; _rootScale = prefab.transform.localScale;
                _backingRotation = backing.localRotation; _backingScale = backing.localScale;
                _height = (top - bottom) * .9f;
                Layer = prefab.layer;
                Queue = source.backingMeshRenderer.sharedMaterial == null ? 3000 : source.backingMeshRenderer.sharedMaterial.renderQueue;
                _prefabId = id;
            }
            pose = new SkynotePresentedPose { RootRotation = _rootRotation, RootScale = _rootScale,
                BackingRotation = _backingRotation, BackingScale = _backingScale, Height = _height };
            return pose.IsValid;
        }

        internal static void Reset() { _prefabId = 0; }
    }
}
