using System;
using System.Collections.Generic;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Owned success events carry a frozen judgment-plane pose, never a note flight position.</summary>
    internal static class SkynoteHitEffectRuntime
    {
        internal const int Capacity = 256;
        internal const double LifetimeMs = 240;
        private struct PendingHit
        {
            internal SkynoteDescriptor Note;
            internal SkynotePresentedPose Pose;
            internal double Clock;
            internal int Frame;
        }
        private sealed class Effect
        {
            internal GameObject Object;
            internal Transform Plane;
            internal MeshRenderer Renderer;
            internal MeshFilter Filter;
            internal MeshRenderer GlowRenderer;
            internal MeshFilter GlowFilter;
            internal MaterialPropertyBlock GlowBlock;
            internal bool HasHalo;
            internal bool Active;
            internal double Age, LastClock;
            internal int MeshFrame = -1;
            internal long Serial;
        }
        private static readonly Effect[] Effects = new Effect[Capacity];
        private static readonly PendingHit[] Pending = new PendingHit[Capacity];
        private static readonly HashSet<long> Accepted = new();
        private static readonly Mesh[] Frames = new Mesh[SkynoteHitGeometry.FrameCount];
        private static SkynotePlan _plan, _retiredPlan;
        private static int _retiredGeneration = -1;
        private static int _generation = -1, _trackId, _parentId, _created, _errors, _head, _pendingCount;
        private static IntPtr _trackPointer, _parentPointer;
        private static long _serial;
        private static double _lastClock = double.NaN;
        private static Material _material;
        private static bool _resourceFailed, _wasPaused;

        private static bool Owns(SkynotePlan plan, Il2Cppifapp.Game.Scenes.Game.Track track, VisualTrackFrame frame)
        {
            if (plan == null || track == null || !SkynoteRuntime.IsVisualCurrent(plan)) return false;
            if (ReferenceEquals(plan, _retiredPlan) && _retiredGeneration == ChartExtState.ChartGeneration) return false;
            Transform parent = frame.NotesParent ?? frame.CameraParent;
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

        // Called only after the current record and native presentation queue committed.
        // The queue's owner envelope holds plan/generation/Track/parent identities.
        internal static void Request(SkynotePlan plan, SkynoteDescriptor note,
            Il2Cppifapp.Game.Scenes.Game.Track track, double nowMs)
        {
            try
            {
                if (note == null || note.NoInput || note.NativeId < 0 || !double.IsFinite(nowMs) ||
                    !VisualTrackFrame.TryCapture(track, out var frame) || !Owns(plan, track, frame)) return;
                if (double.IsFinite(_lastClock) && nowMs < _lastClock - .001)
                { ResetForChartSwitch(); return; }
                if (!SkynoteVisualPose.TryAtJudgment(note, frame, track.flickRightNotePrefab, out var pose))
                    throw new InvalidOperationException("Skynote judgment-plane pose unavailable");
                pose.Bind(note, track, frame, 0, nowMs);
                if (!Accepted.Add(note.NativeId)) return;
                if (_pendingCount == Capacity)
                { Pending[_head] = default; _head = (_head + 1) % Capacity; _pendingCount--; }
                Pending[(_head + _pendingCount) % Capacity] = new PendingHit
                { Note = note, Pose = pose, Clock = nowMs, Frame = Time.frameCount };
                _pendingCount++;
            }
            catch (Exception error) { Failure(error); }
        }

        // SAME post-TrackMove frame as the note meshes; independent of skin failures.
        internal static void Tick(SkynotePlan plan, Il2Cppifapp.Game.Scenes.Game.Track track, VisualTrackFrame frame)
        {
            try
            {
                if (plan == null || track == null || !SkynoteRuntime.IsVisualCurrent(plan))
                {
                    if (_plan != null) ResetForChartSwitch();
                    return;
                }
                if (!double.IsFinite(frame.NowMs) || !Owns(plan, track, frame)) return;
                double now = frame.NowMs;
                if (double.IsFinite(_lastClock) && now < _lastClock - .001)
                { ResetForChartSwitch(); return; }
                _lastClock = now;
                bool paused = TimingGroupRuntime.IsVisualClockPaused || TimingGroupRuntime.IsResumeTransition();
                bool advance = !paused && !_wasPaused;
                _wasPaused = paused;
                for (int i = 0; i < _created; i++)
                {
                    Effect effect = Effects[i];
                    if (!effect.Active) continue;
                    try
                    {
                        if (effect.Object == null || effect.Plane == null || effect.Renderer == null || effect.Filter == null ||
                            effect.HasHalo && (effect.GlowRenderer == null || effect.GlowFilter == null || effect.GlowBlock == null))
                        { Destroy(effect); continue; }
                        if (advance) effect.Age += Math.Max(0, now - effect.LastClock);
                        effect.LastClock = now;
                        if (effect.Age >= LifetimeMs)
                        { effect.Active = false; effect.Object.SetActive(false); continue; }
                        Present(effect);
                    }
                    catch (Exception error) { Destroy(effect); Failure(error); }
                }
                // Initialize once on a valid visual pass, before the first hit.
                if (!EnsureResources(plan, track, frame)) { ClearPending(); return; }
                if (paused) return;
                while (_pendingCount > 0)
                {
                    PendingHit hit = Pending[_head];
                    Pending[_head] = default; _head = (_head + 1) % Capacity; _pendingCount--;
                    if (hit.Frame > Time.frameCount || hit.Clock > now + .001)
                    { ResetForChartSwitch(); return; }
                    try { if (hit.Pose.Matches(hit.Note, track, frame)) Spawn(hit.Pose, frame); }
                    catch (Exception error) { Failure(error); }
                }
            }
            catch (Exception error) { Failure(error); }
        }

        private static void Spawn(SkynotePresentedPose pose, VisualTrackFrame frame)
        {
            Transform parent = frame.NotesParent ?? frame.CameraParent;
            if (!pose.IsValid || parent == null) return;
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
            if (effect.Object == null || effect.Plane == null || effect.Renderer == null || effect.Filter == null ||
                            effect.HasHalo && (effect.GlowRenderer == null || effect.GlowFilter == null || effect.GlowBlock == null))
            { Destroy(effect); Effects[selected] = effect = Create(); }
            try
            {
                Transform root = effect.Object.transform;
                root.SetParent(parent, false);
                root.localPosition = pose.Center;
                root.localRotation = pose.RootRotation; root.localScale = pose.RootScale;
                effect.Plane.localPosition = default;
                effect.Plane.localRotation = pose.BackingRotation;
                effect.Plane.localScale = Vector3.Scale(pose.BackingScale, new Vector3(pose.Height, pose.Height, pose.Height));
                effect.Age = 0; effect.LastClock = frame.NowMs; effect.Serial = ++_serial;
                effect.MeshFrame = -1;
                Present(effect); effect.Object.SetActive(true); effect.Active = true;
            }
            catch { Destroy(effect); throw; }
        }

        private static void Present(Effect effect)
        {
            int index = SkynoteHitGeometry.FrameIndex(effect.Age);
            if (effect.MeshFrame == index) return;
            effect.Filter.sharedMesh = Frames[index];
            if (effect.HasHalo)
            {
                effect.GlowFilter.sharedMesh = SkynoteHitGlowResources.Frame(index);
                effect.GlowBlock.Clear();
                float intensity = (float)SkynoteHitGeometry.HaloIntensity(effect.Age);
                effect.GlowBlock.SetColor(SkynoteHitGlowResources.TintId, SkynoteHitGlowResources.Tint(intensity));
                effect.GlowRenderer.SetPropertyBlock(effect.GlowBlock);
                SkynoteHitGlowResources.TraceSubmission(effect.GlowRenderer, effect.GlowFilter.sharedMesh, intensity);
            }
            effect.MeshFrame = index;
        }

        private static bool EnsureResources(SkynotePlan plan, Il2Cppifapp.Game.Scenes.Game.Track track, VisualTrackFrame frame)
        {
            if (_material != null && Frames[Frames.Length - 1] != null)
            { SkynoteHitGlowResources.Ensure(SkynoteVisualPose.Queue + 2, track.flickRightNotePrefab); return true; }
            if (_resourceFailed || plan.Notes.Count == 0) return false;
            if (!SkynoteVisualPose.TryTemplate(track.flickRightNotePrefab, out _)) return false;
            _resourceFailed = true;
            try
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) throw new InvalidOperationException("Skynote hit shader unavailable");
                _material = new Material(shader)
                { name = "IFCE_SkynoteHitMaterial", renderQueue = SkynoteVisualPose.Queue + 1 };
                _material.mainTexture = Texture2D.whiteTexture;
                _material.SetColor(Shader.PropertyToID("_Color"), new Color(1, 1, 1, 1));
                for (int i = 0; i < Frames.Length; i++)
                {
                    var geometry = SkynoteHitGeometry.Build(i);
                    int count = geometry.Vertices.Count;
                    var vertices = new Vector3[count];
                    var colors = new Color[count];
                    for (int v = 0; v < count; v++)
                    {
                        var point = geometry.Vertices[v];
                        vertices[v] = new Vector3(point.X, point.Y, 0);
                        colors[v] = new Color(point.R, point.G, point.B, point.A);
                    }
                    // Register before native setters to clean partially initialized meshes.
                    var mesh = new Mesh { name = "IFCE_SkynoteHitTriangle" };
                    Frames[i] = mesh;
                    mesh.vertices = vertices; mesh.colors = colors; mesh.uv = new Vector2[count];
                    mesh.triangles = geometry.Indices.ToArray(); mesh.RecalculateBounds();
                }
                SkynoteHitGlowResources.Ensure(SkynoteVisualPose.Queue + 2, track.flickRightNotePrefab);
                _resourceFailed = false;
                return true;
            }
            catch { DestroyResources(); throw; }
        }

        private static Effect Create()
        {
            GameObject obj = null, plane = null, glow = null;
            try
            {
                obj = new GameObject("IFCE_SkynoteHit") { layer = SkynoteVisualPose.Layer };
                obj.SetActive(false);
                plane = new GameObject("IFCE_SkynoteHitPlane") { layer = SkynoteVisualPose.Layer };
                plane.transform.SetParent(obj.transform, false);
                var filter = plane.AddComponent<MeshFilter>();
                var renderer = plane.AddComponent<MeshRenderer>(); renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                var effect = new Effect { Object = obj, Plane = plane.transform, Renderer = renderer, Filter = filter };
                if (SkynoteHitGlowResources.Ready)
                {
                    glow = new GameObject("IFCE_SkynoteAdditiveHalo") { layer = SkynoteVisualPose.Layer };
                    glow.transform.SetParent(plane.transform, false);
                    effect.GlowFilter = glow.AddComponent<MeshFilter>();
                    effect.GlowRenderer = glow.AddComponent<MeshRenderer>();
                    effect.GlowRenderer.sharedMaterial = SkynoteHitGlowResources.SharedMaterial;
                    effect.GlowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    effect.GlowRenderer.receiveShadows = false;
                    effect.GlowBlock = new MaterialPropertyBlock(); effect.HasHalo = true;
                }
                return effect;
            }
            catch
            {
                if (glow != null) UnityEngine.Object.Destroy(glow);
                if (plane != null) UnityEngine.Object.Destroy(plane);
                if (obj != null) UnityEngine.Object.Destroy(obj);
                throw;
            }
        }
        private static void Destroy(Effect effect)
        {
            if (effect == null) return;
            try { if (effect.Object != null) effect.Object.SetActive(false); } catch { }
            try { if (effect.Object != null) UnityEngine.Object.Destroy(effect.Object); } catch { }
            effect.Object = null; effect.Plane = null; effect.Renderer = null; effect.Filter = null;
            try { effect.GlowBlock?.Clear(); } catch { }
            effect.GlowRenderer = null; effect.GlowFilter = null; effect.GlowBlock = null; effect.HasHalo = false;
            effect.Active = false; effect.MeshFrame = -1;
        }
        private static void ClearPending()
        {
            Array.Clear(Pending, 0, Pending.Length); _head = 0; _pendingCount = 0;
        }
        private static void DestroyResources()
        {
            for (int i = 0; i < Frames.Length; i++)
            { if (Frames[i] != null) UnityEngine.Object.Destroy(Frames[i]); Frames[i] = null; }
            if (_material != null) UnityEngine.Object.Destroy(_material);
            _material = null;
            SkynoteHitGlowResources.Reset();
        }
        internal static void HideReplayOutput()
        {
            ClearPending();
            for (int i = 0; i < _created; i++)
            {
                var effect = Effects[i];
                if (effect.Object != null) effect.Object.SetActive(false);
                effect.Active = false;
            }
        }

        internal static void ResetForChartSwitch()
        {
            // Ordinary charts have no owner/resources; do not clear fixed arrays every frame.
            if (_plan == null && _retiredPlan == null && _created == 0 && _pendingCount == 0 &&
                _material == null && Frames[0] == null && !_resourceFailed && !SkynoteHitGlowResources.HasState) return;
            for (int i = 0; i < _created; i++) { Destroy(Effects[i]); Effects[i] = null; }
            DestroyResources(); ClearPending(); Accepted.Clear();
            _resourceFailed = false; _wasPaused = false; _created = 0;
            _plan = _retiredPlan = null; _retiredGeneration = -1; _generation = -1; _trackId = _parentId = 0;
            _trackPointer = _parentPointer = IntPtr.Zero; _serial = 0; _lastClock = double.NaN;
            SkynoteVisualPose.Reset();
            SkynoteVisualRuntime.InvalidatePresentedPoses();
        }
        private static void Failure(Exception error)
        {
            if (_errors++ < 5) ChartExtMod.Log.Error("[ChartExt] Skynote hit effect failed: " + error);
        }
    }
}
