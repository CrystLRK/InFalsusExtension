using System;
using System.Collections.Generic;
using System.IO;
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
            internal MeshRenderer Renderer;
            internal MaterialPropertyBlock Properties;
            internal int Seen;
        }
        private static SkynotePlan _plan;
        private static int _generation = -1;
        private static IntPtr _track;
        private static readonly List<Group> Groups = new();
        private static readonly Dictionary<long, Visual> Assigned = new();
        private static readonly List<long> Dead = new();
        private static readonly Stack<Visual> Pool = new();
        private static Mesh _mesh;
        private static Material _material;
        private static Texture2D _texture;
        private static int _serial;
        private static int _errors;
        private static bool _failed;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        internal static void Tick(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            SkynotePlan plan = SkynoteRuntime.CurrentPlan;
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
                EnsureResources();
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
                            visual = Pool.Count > 0 ? Pool.Pop() : Create(frame.NotesParent ?? frame.CameraParent);
                            Assigned.Add(note.SourceId, visual);
                        }
                        visual.Seen = serial;
                        Transform transform = visual.Object.transform;
                        transform.localPosition = new Vector3(
                            frame.RestPosition.x + ((float)note.Center - 0.5f) * frame.TrackWidth,
                            frame.RestPosition.y,
                            frame.RestPosition.z + (float)frame.Distance(lead));
                        transform.localRotation = Quaternion.identity;
                        transform.localScale = new Vector3((float)note.Width * frame.TrackWidth, 0.16f, 1f);
                        Color color = new Color(1f, 1f, 1f, frame.Alpha(lead, note.NoClip));
                        visual.Properties.SetColor(ColorId, color);
                        visual.Properties.SetColor(BaseColorId, color);
                        visual.Renderer.SetPropertyBlock(visual.Properties);
                        visual.Object.SetActive(true);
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

        private static void EnsureResources()
        {
            if (_material != null) return;
            Shader shader = Shader.Find("Unlit/StenciledUnlitSprite") ?? Shader.Find("Sprites/Default");
            if (shader == null) throw new InvalidOperationException("Skynote sprite shader is unavailable");
            using (Stream stream = typeof(SkynoteVisualRuntime).Assembly.GetManifestResourceStream("IFCE.Skynote.png"))
            {
                if (stream == null) throw new InvalidDataException("Skynote embedded texture is missing");
                byte[] bytes = new byte[checked((int)stream.Length)];
                int offset = 0;
                while (offset < bytes.Length)
                {
                    int count = stream.Read(bytes, offset, bytes.Length - offset);
                    if (count == 0) throw new EndOfStreamException();
                    offset += count;
                }
                _texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ScreenImageDecode.LoadImage(_texture, bytes, true))
                    throw new InvalidDataException("Skynote embedded texture decode failed");
                _texture.name = "IFCE_SkynoteTexture";
                _texture.wrapMode = TextureWrapMode.Clamp;
            }
            _material = new Material(shader) { name = "IFCE_SkynoteMaterial", mainTexture = _texture, renderQueue = 4000 };
            _material.SetColor("_Color", Color.white);
            _material.SetColor("_BaseColor", Color.white);
            _material.SetTexture("_MainTex", _texture);
            _material.SetTexture("_BaseMap", _texture);
            _material.SetInt("_Stencil", 0); _material.SetInt("_ZWrite", 0);
            _material.SetInt("_ZTest", 8); _material.SetInt("_Cull", 0);
            _material.SetInt("_SrcBlend", 5); _material.SetInt("_DstBlend", 10);
            _mesh = new Mesh { name = "IFCE_SkynoteQuad" };
            // Native Flick templates face along Z: artwork stands in XY, with
            // its lower edge on the sky plane rather than lying flat in XZ.
            _mesh.vertices = new Vector3[] { new(-0.5f,0f,0f), new(0.5f,0f,0f), new(0.5f,1f,0f), new(-0.5f,1f,0f) };
            _mesh.uv = new Vector2[] { new(0f,0f),new(1f,0f),new(1f,1f),new(0f,1f) };
            _mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            _mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            _mesh.RecalculateBounds();
        }

        private static Visual Create(Transform parent)
        {
            var go = new GameObject("IFCE_Skynote") { layer = 7 };
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.SetActive(false);
            return new Visual { Object = go, Renderer = renderer, Properties = new MaterialPropertyBlock() };
        }

        internal static void ResetForChartSwitch()
        {
            foreach (var visual in Assigned.Values) if (visual.Object != null) { visual.Object.SetActive(false); UnityEngine.Object.Destroy(visual.Object); }
            foreach (var visual in Pool) if (visual.Object != null) { visual.Object.SetActive(false); UnityEngine.Object.Destroy(visual.Object); }
            Assigned.Clear(); Pool.Clear(); Dead.Clear(); Groups.Clear();
            if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
            if (_material != null) UnityEngine.Object.Destroy(_material);
            if (_texture != null) UnityEngine.Object.Destroy(_texture);
            _mesh = null; _material = null; _texture = null;
            _plan = null; _track = IntPtr.Zero; _generation = -1; _serial = 0; _failed = false;
        }
    }
}
