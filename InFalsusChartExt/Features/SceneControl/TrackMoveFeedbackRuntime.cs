#if LAYER_CANVAS
using System;
using System.Collections.Generic;
using UnityEngine;
#if BEPINEX
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.Game;
#else
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.Game;
#endif
using Object = UnityEngine.Object;

namespace InFalsusChartExt
{
    // The game consumes the cursor's world position and owns the animation pools.
    // Move only independent draws, using the same absolute pose as TrackMoveRuntime.
    internal static class TrackMoveFeedbackRuntime
    {
        internal readonly struct Plane
        {
            internal readonly Vector3 Pivot, Normal;
            private readonly Vector3 _up;
            private readonly float _sky, _ground, _left, _right;
            internal readonly bool Valid;

            private Plane(Transform line, Transform sky, Transform ground, Transform left, Transform right)
            {
                Pivot = line.position;
                Normal = line.forward;
                _up = line.up;
                _sky = Vector3.Dot(sky.position - Pivot, _up);
                _ground = Vector3.Dot(ground.position - Pivot, _up);
                _left = Vector3.Dot(left.position - Pivot, _up);
                _right = Vector3.Dot(right.position - Pivot, _up);
                Valid = _sky > _ground && _left > _ground && _right > _ground;
            }

            internal static Plane Capture(Transform line)
            {
                var sky = line.Find("JUDGE_SKY");
                var ground = line.Find("JUDGE_MAIN");
                var left = line.Find("JUDGE_SHIFT");
                var right = line.Find("JUDGE_SPACE");
                return sky && ground && left && right ? new Plane(line, sky, ground, left, right) : default;
            }

            // Match the actual judgement heights. X is unrestricted (including free keys).
            internal bool Contains(Vector3 point)
            {
                float h = Vector3.Dot(point - Pivot, _up);
                const float tolerance = 0.005f;
                return Math.Abs(h) < tolerance || Math.Abs(h - _ground) < tolerance ||
                    Math.Abs(h - _sky) < tolerance || Math.Abs(h - _left) < tolerance ||
                    Math.Abs(h - _right) < tolerance;
            }
        }

        private readonly struct Pose
        {
            internal readonly Plane Basis;
            internal readonly Quaternion Rotation;
            private readonly Vector3 _origin;

            internal Pose(Plane basis, Vector3 offset, Quaternion rotation)
            {
                Basis = basis;
                Rotation = rotation;
                _origin = basis.Pivot + offset;
            }

            internal Vector3 Move(Vector3 point) => _origin + Rotation * (point - Basis.Pivot);
        }

        private readonly struct Projection
        {
            private readonly Vector3 _from, _to;
            internal readonly float Scale;
            private Projection(Vector3 from, Vector3 to, float scale)
            {
                _from = from;
                _to = to;
                Scale = scale;
            }

            // GameScene projects the judgement plus a world-space Y offset. Reconstruct
            // the anchor from the root, never from a bouncing or expanding child.
            internal static bool TryCreate(Camera camera, Pose pose, Vector3 root, out Projection result)
            {
                result = default;
                Vector3 from = camera.WorldToScreenPoint(root);
                if (!VisibleDepth(camera, from)) return false;
                Ray ray = camera.ScreenPointToRay(from);
                Vector3 normal = pose.Basis.Normal;
                float denominator = Vector3.Dot(ray.direction, normal);
                if (Math.Abs(denominator) < 1e-5f) return false;
                var lift = new Vector3(0, 0.075f, 0);
                float distance = Vector3.Dot(pose.Basis.Pivot + lift - ray.origin, normal) / denominator;
                if (!(distance > 0)) return false;
                Vector3 point = ray.origin + ray.direction * distance - lift;
                if (!pose.Basis.Contains(point)) return false;
                Vector3 original = camera.WorldToScreenPoint(point + lift);
                Vector3 target = camera.WorldToScreenPoint(pose.Move(point) + lift);
                if (!VisibleDepth(camera, original) || !VisibleDepth(camera, target)) return false;
                result = new Projection(from, target, original.z / target.z);
                return true;
            }

            internal bool Map(Camera camera, Vector3 world, out Vector3 position)
            {
                position = default;
                Vector3 pixel = camera.WorldToScreenPoint(world);
                if (!VisibleDepth(camera, pixel)) return false;
                pixel.x = _to.x + (pixel.x - _from.x) * Scale;
                pixel.y = _to.y + (pixel.y - _from.y) * Scale;
                position = camera.ScreenToWorldPoint(pixel);
                return Finite(position);
            }
        }

        private static bool Finite(Vector3 p) =>
            float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);
        private static bool VisibleDepth(Camera camera, Vector3 p) =>
            Finite(p) && p.z > camera.nearClipPlane && p.z < camera.farClipPlane;

        private static Session _current;
        private static int _warningGeneration = -1;

        private static void Warn(Exception error)
        {
            if (_warningGeneration == ChartExtState.ChartGeneration) return;
            _warningGeneration = ChartExtState.ChartGeneration;
            ChartExtMod.Log.Warning("[ChartExt] TRACKMOVE feedback: " + error.Message);
        }

        internal static void Publish(Track track, IntPtr chart, Plane basis, Vector3 offset, Quaternion rotation)
        {
            try
            {
                if (!basis.Valid || !ChartRuntimeContext.IsActive ||
                    !CustomSong.Lifecycle.CustomSongRuntime.SelectionCurrent)
                {
                    Reset();
                    return;
                }
                if (_current == null || !_current.Matches(track, chart))
                {
                    Reset();
                    _current = new Session(track, chart);
                }
                _current.Publish(new Pose(basis, offset, rotation));
            }
            catch (Exception error) { Release(); Warn(error); }
        }

        internal static Vector3 CursorPoint(Track track, Transform cursor, Vector3 original)
        {
            var session = _current;
            return session != null && session.Frame == Time.frameCount &&
                session.Track == track && session.Cursor == cursor && session.Cursors != null
                ? session.Motion.Move(original) : original;
        }

        internal static void LateTick()
        {
            var session = _current;
            if (session == null || session.Frame < 0) return;
            try
            {
                var player = Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                if (!ChartRuntimeContext.IsActive || !CustomSong.Lifecycle.CustomSongRuntime.SelectionCurrent ||
                    !session.Matches(Track.IfceRef0001, player?.IfceRef0222?.Pointer ?? IntPtr.Zero))
                {
                    Reset();
                    return;
                }
                var core = CoreScene.IfceRef0403;
                var camera = core == null ? null : core.MainCamera;
                if (Time.frameCount != session.Frame || !camera || !camera.isActiveAndEnabled || camera.orthographic)
                {
                    Release();
                    return;
                }
                session.Draw(camera);
            }
            catch (Exception error) { Release(); Warn(error); }
        }

        internal static void Release() => _current?.Release();
        internal static void Reset()
        {
            var previous = _current;
            _current = null;
            try { previous?.Dispose(); }
            catch (Exception error) { Warn(error); }
        }

        private sealed class Session : IDisposable
        {
            private const int MaxChildren = 128;
            internal readonly Track Track;
            private readonly IntPtr _chart;
            private readonly int _generation;
            internal int Frame = -1;
            internal Pose Motion;
            internal Transform Cursor;
            private Transform _ghost, _container;
            internal Group Cursors;
            private int _childCount = -1;
            private readonly Group[] _pending = new Group[MaxChildren];
            private int _count, _drawFrame = -1;
            private bool _checking;
            private Canvas.WillRenderCanvases _render;
            private readonly List<Group> _texts = new();
            private readonly GameObject _drawRoot;

            internal Session(Track track, IntPtr chart)
            {
                Track = track;
                _chart = chart;
                _generation = ChartExtState.ChartGeneration;
                _drawRoot = new GameObject("IFCE TrackMove Feedback");
                try
                {
                    _render = Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Canvas.WillRenderCanvases>(
                        new Action(BeforeRender));
                    Canvas.willRenderCanvases += _render;
                }
                catch (Exception error) { _render = null; Warn(error); }
            }

            internal bool Matches(Track track, IntPtr chart) =>
                _generation == ChartExtState.ChartGeneration && track && Track == track &&
                _chart == chart && _drawRoot;

            internal void Publish(Pose pose)
            {
                ClearPending();
                Motion = pose;
                Frame = Time.frameCount;
                Transform cursor = Track.skyCursor, ghost = Track.skyGhostCursor;
                if (Cursor == cursor && _ghost == ghost && (Cursors == null || Cursors.Valid)) return;
                Cursors?.Dispose();
                Cursors = null;
                Cursor = cursor;
                _ghost = ghost;
                if (!cursor || !ghost) return;
                try
                {
                    var main = cursor.GetComponentsInChildren<MeshRenderer>(true);
                    var trail = ghost.GetComponentsInChildren<MeshRenderer>(true);
                    if (main.Length != 1 || trail.Length != 1 || main[0] != Track.skyCursorMeshRenderer ||
                        main[0] == trail[0]) return;
                    Cursors = new Group(null, _drawRoot.transform, main[0], trail[0]);
                }
                catch (Exception error) { Warn(error); }
            }

            internal void Draw(Camera camera)
            {
                ClearPending();
                Cursors?.Draw(camera, Motion);
                var scene = GameScene.IfceRef0034;
                Transform root = scene == null ? null : scene.c2dSceneContainer;
                int count = root ? root.childCount : 0;
                if (!root || count > MaxChildren)
                {
                    ClearTexts();
                    return;
                }
                if (_container != root || _childCount > count)
                {
                    ClearTexts();
                    _container = root;
                    _childCount = 0;
                }
                if (_childCount < count)
                {
                    int first = _childCount;
                    _childCount = count;
                    for (int i = first; i < count; i++)
                    {
                        Transform child = root.GetChild(i);
                        if (!child) continue;
                        var text = child.GetComponent<JudgementText>();
                        if (!text || !text.asset) continue;
                        try
                        {
                            var channels = new List<MeshRenderer>(4);
                            bool valid = true;
                            foreach (var asset in new[] { text.asset, text.burstAsset, text.earlyAsset, text.lateAsset })
                            {
                                if (!asset) continue;
                                var renderer = asset.GetComponent<MeshRenderer>();
                                if (!renderer || renderer.transform.parent != child || channels.Contains(renderer))
                                {
                                    valid = false;
                                    break;
                                }
                                channels.Add(renderer);
                            }
                            if (valid && channels.Count != 0)
                                _texts.Add(new Group(text, _drawRoot.transform, channels.ToArray()));
                        }
                        catch (Exception error) { Warn(error); }
                    }
                }
                foreach (var group in _texts)
                {
                    if (!group.Text)
                    {
                        ClearTexts();
                        return;
                    }
                    if (!group.Text.isActiveAndEnabled)
                    {
                        group.Release();
                        continue;
                    }
                    if (group.Text.transform.parent != root || !group.Valid)
                    {
                        ClearTexts();
                        return;
                    }
                    group.Draw(camera, Motion);
                    if (group.Pending != 0 && _render is not null) _pending[_count++] = group;
                }
                _drawFrame = Frame;
            }

            private void ClearPending()
            {
                _drawFrame = -1;
                if (_count == 0) return;
                Array.Clear(_pending, 0, _count);
                _count = 0;
            }

            // A pooled text can be active before its animation enables the individual meshes.
            // Forced canvas rebuilds may run early. Keep unlit channels until this frame ends.
            private void BeforeRender()
            {
                if (_checking || _count == 0 || _current != this || _drawFrame != Frame) return;
                _checking = true;
                try
                {
                    if (Frame != Time.frameCount) { ClearPending(); return; }
                    if (!ChartRuntimeContext.IsActive ||
                        !CustomSong.Lifecycle.CustomSongRuntime.SelectionCurrent ||
                        !Matches(Track.IfceRef0001, Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028?.IfceRef0222?.Pointer ?? IntPtr.Zero) ||
                        !Track.isActiveAndEnabled || !_container || GameScene.IfceRef0034?.c2dSceneContainer != _container ||
                        _container.childCount != _childCount)
                    {
                        ClearTexts();
                        return;
                    }
                    var camera = CoreScene.IfceRef0403?.MainCamera;
                    if (!camera || !camera.isActiveAndEnabled || camera.orthographic)
                    {
                        ClearPending();
                        foreach (var text in _texts) text.Release();
                        return;
                    }
                    for (int i = _count - 1; i >= 0; --i)
                    {
                        var group = _pending[i];
                        if (!group.Text || !group.Text.isActiveAndEnabled || group.Text.transform.parent != _container)
                            group.Release();
                        else if (group.HasNewChannel())
                            group.Draw(camera, Motion);
                        if (group.Pending != 0) continue;
                        _pending[i] = _pending[--_count];
                        _pending[_count] = null;
                    }
                }
                catch (Exception error) { ClearPending(); Warn(error); }
                finally { _checking = false; }
            }

            private void ClearTexts()
            {
                ClearPending();
                foreach (var group in _texts) group.Dispose();
                _texts.Clear();
                _container = null;
                _childCount = -1;
            }

            internal void Release()
            {
                if (Frame < 0) return;
                Frame = -1;
                ClearPending();
                Cursors?.Release();
                foreach (var group in _texts) group.Release();
            }

            public void Dispose()
            {
                Release();
                if (_render is not null)
                {
                    try { Canvas.willRenderCanvases -= _render; }
                    catch (Exception error) { Warn(error); }
                    _render = null;
                }
                ClearTexts();
                Cursors?.Dispose();
                if (_drawRoot) Object.Destroy(_drawRoot);
            }
        }

        // One transaction covers both cursors, or all live channels of one feedback.
        private sealed class Group : IDisposable
        {
            internal readonly JudgementText Text;
            private readonly Part[] _parts;
            private bool _failed, _presented;

            internal Group(JudgementText text, Transform root, params MeshRenderer[] sources)
            {
                Text = text;
                _parts = new Part[sources.Length];
                for (int i = 0; i < sources.Length; i++) _parts[i] = new Part(root, sources[i]);
            }

            internal bool Valid
            {
                get
                {
                    foreach (var part in _parts) if (!part.Valid) return false;
                    return true;
                }
            }

            internal int Pending { get; private set; }

            internal bool HasNewChannel()
            {
                for (int i = 0; i < _parts.Length; ++i)
                    if ((Pending & (1 << i)) != 0 && _parts[i].NewlyVisible) return true;
                return false;
            }

            internal void Draw(Camera camera, Pose pose)
            {
                if (_failed) return;
                try
                {
                    Projection projection = default;
                    if (Text && !Projection.TryCreate(camera, pose, Text.transform.position, out projection))
                    {
                        Release();
                        return;
                    }
                    foreach (var part in _parts)
                    {
                        if (!part.Prepare(camera, pose, Text != null, projection))
                        {
                            Release();
                            return;
                        }
                    }
                    _presented = true;
                    Pending = 0;
                    for (int i = 0; i < _parts.Length; ++i)
                    {
                        var part = _parts[i];
                        part.Commit();
                        if (part.Waiting && Text is not null) Pending |= 1 << i;
                    }
                }
                catch (Exception error)
                {
                    _failed = true;
                    Release();
                    Warn(error);
                }
            }

            internal void Release()
            {
                Pending = 0;
                if (!_presented) return;
                foreach (var part in _parts) part.Release();
                _presented = false;
            }

            public void Dispose()
            {
                foreach (var part in _parts) part.Dispose();
            }
        }

        private sealed class Part : IDisposable
        {
            private readonly Transform _parent;
            private readonly MeshRenderer _source;
            private readonly MeshFilter _filter;
            private readonly Transform _sourceTransform;
            private GameObject _node;
            private MeshRenderer _view;
            private MeshFilter _mesh;
            private MaterialPropertyBlock _properties;
            private Il2CppSystem.Collections.Generic.List<Material> _slots;
            private bool _owned, _ready;
            internal bool Waiting { get; private set; }
            internal bool NewlyVisible => !_source || (_source.enabled && _source.gameObject.activeInHierarchy &&
                !_source.forceRenderingOff);

            internal Part(Transform parent, MeshRenderer source)
            {
                _parent = parent;
                _source = source;
                _sourceTransform = source.transform;
                _filter = source.GetComponent<MeshFilter>();
            }

            internal bool Valid => _source && _filter;

            internal bool Prepare(Camera camera, Pose pose, bool text, Projection projection)
            {
                _ready = false;
                if (!Valid) return false;
                Waiting = !_source.enabled || !_source.gameObject.activeInHierarchy;
                if (Waiting || (!_owned && _source.forceRenderingOff)) return true;
                var mesh = _filter.sharedMesh;
                if (!mesh) return false;
                var position = _sourceTransform.position;
                var rotation = _sourceTransform.rotation;
                var scale = _sourceTransform.lossyScale;
                if (text)
                {
                    if (!projection.Map(camera, position, out position)) return false;
                    scale.x *= projection.Scale;
                    scale.y *= projection.Scale;
                }
                else
                {
                    position = pose.Move(position);
                    rotation = pose.Rotation * rotation;
                    if (!VisibleDepth(camera, camera.WorldToScreenPoint(position))) return false;
                }
                if (!Finite(scale)) return false;

                _slots ??= new Il2CppSystem.Collections.Generic.List<Material>();
                _source.GetSharedMaterials(_slots);
                if (_slots.Count != 1 || !_slots[0]) return false;
                if (!_node)
                {
                    _node = new GameObject("IFCE TrackMove Draw");
                    _node.transform.SetParent(_parent, false);
                    _mesh = _node.AddComponent<MeshFilter>();
                    _view = _node.AddComponent<MeshRenderer>();
                    _view.enabled = false;
                    _properties = new MaterialPropertyBlock();
                    _view.renderingLayerMask = _source.renderingLayerMask;
                    _view.allowOcclusionWhenDynamic = _source.allowOcclusionWhenDynamic;
                    _view.shadowCastingMode = _source.shadowCastingMode;
                    _view.receiveShadows = _source.receiveShadows;
                    _view.lightProbeUsage = _source.lightProbeUsage;
                    _view.reflectionProbeUsage = _source.reflectionProbeUsage;
                    _view.motionVectorGenerationMode = _source.motionVectorGenerationMode;
                }
                var target = _node.transform;
                target.SetPositionAndRotation(position, rotation);
                target.localScale = scale;
                _node.layer = _source.gameObject.layer;
                _view.sortingLayerID = _source.sortingLayerID;
                _view.sortingOrder = _source.sortingOrder;
                if (_mesh.sharedMesh != mesh) _mesh.sharedMesh = mesh;
                if (_view.sharedMaterial != _slots[0]) _view.sharedMaterial = _slots[0];
                _properties.Clear();
                _source.GetPropertyBlock(_properties);
                _view.SetPropertyBlock(_properties);
                _ready = true;
                return true;
            }

            internal void Commit()
            {
                if (!_ready) { Release(); return; }
                if (!_view.enabled) _view.enabled = true;
                if (!_owned || !_source.forceRenderingOff)
                {
                    _owned = true;
                    _source.forceRenderingOff = true;
                }
            }

            internal void Release()
            {
                try { if (_view && _view.enabled) _view.enabled = false; }
                catch (Exception error) { Warn(error); }
                try { if (_owned && _source) _source.forceRenderingOff = false; }
                catch (Exception error) { Warn(error); }
                _owned = false;
            }

            public void Dispose()
            {
                Release();
                try { if (_node) Object.Destroy(_node); }
                catch (Exception error) { Warn(error); }
            }
        }
    }
}
#endif
