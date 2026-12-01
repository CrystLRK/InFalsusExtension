using System;
using System.Collections.Generic;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Owned bounded success-only effect pool, independent of score/native note pools.</summary>
    internal static class SkynoteHitEffectRuntime
    {
        internal const int Capacity = 256;
        internal const double LifetimeMs = 240;
        private sealed class Effect
        {
            internal GameObject Object;
            internal MeshRenderer Renderer;
            internal MaterialPropertyBlock Block;
            internal bool Active;
            internal double Age, LastClock;
            internal float Height;
            internal long Serial;
        }
        private static readonly Effect[] Effects = new Effect[Capacity];
        private static readonly HashSet<long> Emitted = new();
        private static SkynotePlan _plan, _retiredPlan;
        private static int _retiredGeneration = -1;
        private static int _generation = -1, _trackId, _parentId, _created, _errors;
        private static IntPtr _trackPointer, _parentPointer;
        private static long _serial;
        private static double _lastClock = double.NaN;
        private static Mesh _mesh;
        private static Material _material;
        private static int _color;
        private static bool _resourceFailed;

        internal static float DiameterScale(double ageMs)
        {
            float p = (float)Math.Clamp(ageMs / LifetimeMs, 0, 1);
            return .6f + 1.6f * (1 - (1 - p) * (1 - p));
        }

        internal static float Opacity(double ageMs)
        {
            float p = (float)Math.Clamp(ageMs / LifetimeMs, 0, 1);
            return (1 - p) * (1 - p);
        }

        private static bool Owns(SkynotePlan plan, Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            if (plan == null || track == null || !SkynoteRuntime.IsVisualCurrent(plan)) return false;
            if (ReferenceEquals(plan, _retiredPlan) && _retiredGeneration == ChartExtState.ChartGeneration) return false;
            Transform parent = track.notesContainer;
            if (parent == null) parent = track.transform;
            if (parent == null) return false;
            int trackId = track.GetInstanceID(), parentId = parent.GetInstanceID();
            if (!ReferenceEquals(_plan, plan) || _generation != ChartExtState.ChartGeneration ||
                _trackPointer != track.Pointer || _trackId != trackId ||
                _parentPointer != parent.Pointer || _parentId != parentId)
            {
                bool staleOwner = ReferenceEquals(_plan, plan) && _generation == ChartExtState.ChartGeneration;
                ResetForChartSwitch();
                if (staleOwner)
                {
                    _retiredPlan = plan; _retiredGeneration = ChartExtState.ChartGeneration;
                    return false;
                }
                _plan = plan; _generation = ChartExtState.ChartGeneration;
                _trackPointer = track.Pointer; _trackId = trackId;
                _parentPointer = parent.Pointer; _parentId = parentId;
            }
            return true;
        }

        // Called only after the current record and presentation queue committed.
        internal static void TrySpawn(SkynotePlan plan, SkynoteDescriptor note,
            Il2Cppifapp.Game.Scenes.Game.Track track, double nowMs)
        {
            try
            {
                if (note.NoInput || !Owns(plan, track) || Emitted.Contains(note.NativeId)) return;
                if (!VisualTrackFrame.TryCapture(track, out var frame)) return;
                frame.NowMs = nowMs;
                if (!SkynoteVisualPose.TryWorld(note, frame, track.flickRightNotePrefab,
                        out Vector3 position, out Quaternion rotation, out float height)) return;
                if (!EnsureResources()) return;
                int selected = -1;
                long oldest = long.MaxValue;
                for (int i = 0; i < _created; i++)
                {
                    if (!Effects[i].Active) { selected = i; break; }
                    if (Effects[i].Serial < oldest) { oldest = Effects[i].Serial; selected = i; }
                }
                if (_created < Capacity && (selected < 0 || Effects[selected].Active))
                {
                    selected = _created;
                    Effects[selected] = Create();
                    _created++;
                }
                if (selected < 0) return;
                Effect effect = Effects[selected];
                if (effect.Object == null)
                {
                    // A destroyed owned object never returns to the active pool.
                    Destroy(effect); Effects[selected] = effect = Create();
                }
                effect.Object.transform.SetPositionAndRotation(position, rotation);
                effect.Height = height; effect.Age = 0; effect.LastClock = nowMs; effect.Serial = ++_serial; effect.Active = true;
                try
                {
                    Present(effect); effect.Object.SetActive(true);
                    Emitted.Add(note.NativeId);
                }
                catch { Destroy(effect); throw; }
                if (!double.IsFinite(_lastClock)) _lastClock = nowMs;
            }
            catch (Exception error) { Failure(error); }
        }

        internal static void Tick(SkynotePlan plan, Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            try
            {
                if (plan == null || track == null || !SkynoteRuntime.IsVisualCurrent(plan))
                {
                    if (_plan != null) ResetForChartSwitch();
                    return;
                }
                if (!Owns(plan, track) || !VisualTrackFrame.TryCapture(track, out var frame)) return;
                double now = frame.NowMs;
                if (!double.IsFinite(now)) return;
                double delta = double.IsFinite(_lastClock) ? now - _lastClock : 0;
                _lastClock = now;
                if (delta < -.001) { ResetForChartSwitch(); return; }
                bool paused = TimingGroupRuntime.IsResumeTransition();
                for (int i = 0; i < _created; i++)
                {
                    Effect effect = Effects[i];
                    if (!effect.Active) continue;
                    if (effect.Object == null || effect.Renderer == null)
                    { effect.Active = false; Destroy(effect); continue; }
                    double elapsed = now - effect.LastClock;
                    effect.LastClock = now;
                    if (!paused) effect.Age += Math.Max(0, elapsed);
                    if (effect.Age >= LifetimeMs)
                    { effect.Active = false; effect.Object.SetActive(false); continue; }
                    Present(effect);
                }
            }
            catch (Exception error) { Failure(error); }
        }

        private static void Present(Effect effect)
        {
            float radius = effect.Height * DiameterScale(effect.Age) * .5f;
            effect.Object.transform.localScale = new Vector3(radius, radius, radius);
            effect.Block.Clear();
            effect.Block.SetColor(_color, new Color(1, 1, 1, Opacity(effect.Age)));
            effect.Renderer.SetPropertyBlock(effect.Block);
        }

        private static bool EnsureResources()
        {
            if (_mesh != null && _material != null) return true;
            if (_resourceFailed) return false;
            _resourceFailed = true;
            const int sides = 48;
            var vertices = new Vector3[sides * 4 + 1];
            var colors = new Color[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[sides * 9];
            colors[sides * 4] = new Color(.52f, .9f, 1f, .18f);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides;
                int v = i * 4, t = i * 9;
                vertices[v] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                vertices[v + 1] = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                vertices[v + 2] = new Vector3(Mathf.Cos(a) * .82f, Mathf.Sin(a) * .82f, 0);
                vertices[v + 3] = new Vector3(Mathf.Cos(b) * .82f, Mathf.Sin(b) * .82f, 0);
                colors[v] = colors[v + 1] = new Color(.22f, .72f, .94f, .8f);
                colors[v + 2] = colors[v + 3] = new Color(.52f, .9f, 1f, 0);
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 2; triangles[t + 4] = v + 1; triangles[t + 5] = v + 3;
                triangles[t + 6] = sides * 4; triangles[t + 7] = v + 2; triangles[t + 8] = v + 3;
            }
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) throw new InvalidOperationException("Skynote hit shader unavailable");
            try
            {
                _mesh = new Mesh { name = "IFCE_SkynoteHitRing" };
                _mesh.vertices = vertices; _mesh.colors = colors; _mesh.uv = uv;
                _mesh.triangles = triangles; _mesh.RecalculateBounds();
                _material = new Material(shader) { name = "IFCE_SkynoteHitMaterial", renderQueue = SkynoteVisualPose.Queue + 1 };
                _material.mainTexture = Texture2D.whiteTexture;
                _color = Shader.PropertyToID("_Color");
                _resourceFailed = false;
                return true;
            }
            catch
            {
                if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
                if (_material != null) UnityEngine.Object.Destroy(_material);
                _mesh = null; _material = null; throw;
            }
        }

        private static Effect Create()
        {
            GameObject obj = null;
            try
            {
                obj = new GameObject("IFCE_SkynoteHit") { layer = SkynoteVisualPose.Layer };
                obj.SetActive(false);
                obj.AddComponent<MeshFilter>().sharedMesh = _mesh;
                var renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                return new Effect { Object = obj, Renderer = renderer, Block = new MaterialPropertyBlock() };
            }
            catch { if (obj != null) UnityEngine.Object.Destroy(obj); throw; }
        }

        private static void Destroy(Effect effect)
        {
            if (effect == null) return;
            try { if (effect.Object != null) effect.Object.SetActive(false); }
            catch { }
            try { if (effect.Object != null) UnityEngine.Object.Destroy(effect.Object); }
            catch { }
            effect.Object = null; effect.Renderer = null; effect.Active = false;
        }

        internal static void ResetForChartSwitch()
        {
            for (int i = 0; i < _created; i++) { Destroy(Effects[i]); Effects[i] = null; }
            if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
            if (_material != null) UnityEngine.Object.Destroy(_material);
            _mesh = null; _material = null; _resourceFailed = false; _created = 0; Emitted.Clear();
            _plan = _retiredPlan = null; _retiredGeneration = -1; _generation = -1; _trackId = _parentId = 0;
            _trackPointer = _parentPointer = IntPtr.Zero; _serial = 0; _lastClock = double.NaN;
            SkynoteVisualPose.Reset();
        }

        private static void Failure(Exception error)
        {
            if (_errors++ < 5) ChartExtMod.Log.Error("[ChartExt] Skynote hit effect failed: " + error);
        }
    }
}
