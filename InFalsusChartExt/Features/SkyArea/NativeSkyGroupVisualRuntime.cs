using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes.Game;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Scenes.Game;
#endif
using UnityEngine;
using LayerKind = InFalsusChartExt.SkyAreaOpacity.NativeLayer;

namespace InFalsusChartExt
{
    // Presents only target leases that survived the game's ordinary sky spawn pass.
    // Mesh, pose, uniform and bracket inputs come from that pass and stay read-only.
    internal static class NativeSkyGroupVisualRuntime
    {
        private const int SkySide = 4;
        private const int SkyAreaType = 5;
        private const int HeadBracketFlag = 0x2000;
        private static readonly NativeLayoutCatalog.TrackPool TrackBracketPool = new("SkyBracket");
        private const int ActiveBracketQueue = 0x20;
        private const int QueueItems = 0x10;
        private const int QueueHead = 0x18;
        private const int QueueCount = 0x20;
        private const int QueueVersion = 0x24;
        private const int BracketTupleStride = 0x18;
        private const int BracketTupleObject = 0x08;
        private const int BracketTupleTransform = 0x10;

        private struct Target
        {
            public SkySafeArea Body, Shadow;
            public bool NoShadow, ShadowOnly;
            public Vector3 Axis;
            public int AlphaGroup;
            public int BracketIndex;
        }

        private static readonly List<Target> Targets = new List<Target>();
        private static readonly List<Transform> Brackets = new List<Transform>();
        private static readonly HashSet<IntPtr> BracketIdentities = new HashSet<IntPtr>();
        private static readonly Dictionary<IntPtr, Display> Displays = new Dictionary<IntPtr, Display>();
        private static readonly List<Display> Presented = new List<Display>();
        private static IntPtr _track, _bracketQueue;
        private static int _generation = -1, _queueVersion, _reports;

        internal static void BeginFrame(Track track)
        {
            ReleasePresented();
            Targets.Clear();
            Brackets.Clear();
            BracketIdentities.Clear();
            _bracketQueue = IntPtr.Zero;
            if (track == null || !BuildProfile.Supports(NativeCapability.SkyBlock) ||
                !BuildProfile.Current.SupportsFeature(VerifiedFeature.NativeSkyGroupVisualRuntime) ||
                (ChartExtState.TimingGroupAngles.Count == 0 && !ChartExtState.HasGroupAlphaTargets))
                return;

            if (_track != track.Pointer || _generation != ChartExtState.CompileGeneration)
            {
                Reset();
                _track = track.Pointer;
                _generation = ChartExtState.CompileGeneration;
            }
            _bracketQueue = ReadBracketQueue(_track);
            if (_bracketQueue != IntPtr.Zero)
                _queueVersion = Marshal.ReadInt32(_bracketQueue + QueueVersion);
        }

        internal static void Capture(Track track)
        {
            if (_bracketQueue == IntPtr.Zero || track == null || track.Pointer != _track ||
                _generation != ChartExtState.CompileGeneration)
                return;
            try
            {
                if (ReadBracketQueue(_track) != _bracketQueue ||
                    Marshal.ReadInt32(_bracketQueue + QueueVersion) == _queueVersion)
                    return;
                int bracketCount = CollectTargets(track);
                if (bracketCount < 0 ||
                    (Targets.Count != 0 && !ReadBrackets(bracketCount)))
                {
                    if (Targets.Count != 0)
                        Report("native sky bracket leases could not be matched");
                    Targets.Clear();
                }
            }
            catch (Exception error)
            {
                Targets.Clear();
                Report(error.Message);
            }
        }

        private static int CollectTargets(Track track)
        {
            var spawn = track.IfceRef0333;
            var side = (IfceRef0008.IfceRef0030)SkySide;
            var sides = LogicalNotePlayer.IfceRef0028?.IfceRef0222?.IfceRef0248;
            if (spawn == null || !spawn.ContainsKey(side) || sides == null || !sides.ContainsKey(side))
                return 0;
            var positions = spawn[side];
            var compiled = sides[side];
            var notes = compiled?.IfceRef0249;
            var band = track.IfceRef0346?.IfceRef0349;
            var shadow = track.IfceRef0347?.IfceRef0349;
            IntPtr slots = NativeNoteSlotTable.SlotBase(SkySide);
            if (positions == null || notes == null || slots == IntPtr.Zero || band == null || shadow == null)
                return -1;

            int count = Marshal.ReadInt32(positions.Pointer + NativeLayoutCatalog.Runtime.ListCount);
            IntPtr items = Marshal.ReadIntPtr(positions.Pointer + NativeLayoutCatalog.Runtime.ListItems);
            if (count < 0 || items == IntPtr.Zero || count > Marshal.ReadInt32(items + NativeLayoutCatalog.ArrayLengthOffset))
                return -1;
            int noteCount = Math.Min(compiled.IfceRef0250, notes.Length);
            int bracketCount = 0;
            for (int i = 0; i < count; i++)
            {
                int position = Marshal.ReadInt32(items + NativeLayoutCatalog.ArrayDataOffset + i * sizeof(int));
                if ((uint)position >= (uint)noteCount)
                    return -1;
                var note = notes[position];
                if ((int)note.IfceRef0366 != SkyAreaType || !band.ContainsKey(note.IfceRef0265))
                    continue;

                IntPtr slot = slots + position * NativeLayoutCatalog.NoteStride;
                long id = note.IfceRef0265;
                if (Marshal.ReadInt64(slot + NativeLayoutCatalog.Note.Id) != id)
                    return -1;

                // The native case leases left followed by right. The count must
                // include unmodified groups so their pairs never shift ownership.
                int bracketIndex = -1;
                int flags = Marshal.ReadInt32(slot + NativeLayoutCatalog.Note.Flags);
                double lead = BitConverter.Int64BitsToDouble(
                    Marshal.ReadInt64(slot + NativeLayoutCatalog.Note.RuntimeLead));
                if ((flags & HeadBracketFlag) != 0 && lead > 5.0)
                {
                    bracketIndex = bracketCount;
                    bracketCount += 2;
                }

                int group = ChartExtState.TimingGroupOf(id);
                if (group <= 0 || SceneControlRuntime.IsNoteHidden(id))
                    continue;
                bool angled = GroupPointFlight.TryGetAxis(group, out Vector3 axis);
                bool alpha = ChartExtState.HasGroupAlphaTarget(group);
                bool noShadow = ChartExtState.NoShadow(group);
                if (!angled && !alpha && !noShadow)
                    continue;
                var body = band[id].Item4;
                var ground = shadow.ContainsKey(id) ? shadow[id].Item4 : null;
                if (!OwnsId(body, id) || !OwnsId(ground, id))
                {
                    Report("native sky body and shadow leases disagree");
                    continue;
                }
                Targets.Add(new Target
                {
                    Body = body,
                    Shadow = ground,
                    NoShadow = noShadow, ShadowOnly = !angled && !alpha,
                    Axis = angled ? axis : Vector3.forward,
                    AlphaGroup = alpha ? group : 0,
                    BracketIndex = bracketIndex,
                });
            }
            return bracketCount;
        }

        private static bool OwnsId(SkySafeArea area, long id) =>
            area != null && area.Pointer != IntPtr.Zero &&
            Marshal.ReadInt64(area.Pointer + NativeLayoutCatalog.SkySafeArea.NativeNoteId) == id;

        private static IntPtr ReadBracketQueue(IntPtr track)
        {
            IntPtr pool = TrackBracketPool.Read(track);
            return pool == IntPtr.Zero ? IntPtr.Zero : Marshal.ReadIntPtr(pool + ActiveBracketQueue);
        }

        private static bool ReadBrackets(int expected)
        {
            int count = Marshal.ReadInt32(_bracketQueue + QueueCount);
            if (count != expected)
                return false;
            if (count == 0)
                return true;
            IntPtr items = Marshal.ReadIntPtr(_bracketQueue + QueueItems);
            if (items == IntPtr.Zero)
                return false;
            int capacity = Marshal.ReadInt32(items + NativeLayoutCatalog.ArrayLengthOffset);
            int index = Marshal.ReadInt32(_bracketQueue + QueueHead);
            if (capacity < count || (uint)index >= (uint)capacity)
                return false;
            for (int i = 0; i < count; i++)
            {
                IntPtr item = items + NativeLayoutCatalog.ArrayDataOffset + index * BracketTupleStride;
                IntPtr root = Marshal.ReadIntPtr(item + BracketTupleTransform);
                if (root == IntPtr.Zero || !BracketIdentities.Add(root))
                    return false;
                var transform = new Transform(root);
                if (transform == null || transform.gameObject == null ||
                    transform.gameObject.Pointer != Marshal.ReadIntPtr(item + BracketTupleObject))
                    return false;
                Brackets.Add(transform);
                if (++index == capacity)
                    index = 0;
            }
            return true;
        }

        internal static void Present(Track track)
        {
            if (Targets.Count == 0 || track == null || track.Pointer != _track)
                return;
            float skyZ = ReadZ(NativeLayoutCatalog.Track.RestPosition);
            float groundZ = ReadZ(NativeLayoutCatalog.Track.HomePosition);
            double now = TimingGroupRuntime.CurrentMs();
            foreach (Target target in Targets)
            {
                if (!Displays.TryGetValue(target.Body.Pointer, out Display display))
                {
                    display = new Display();
                    Displays.Add(target.Body.Pointer, display);
                }
                try
                {
                    float opacity = target.AlphaGroup > 0
                        ? ChartExtState.GroupAlphaAt(target.AlphaGroup, now) : 1f;
                    if (display.TryPresent(target, skyZ, groundZ, opacity))
                    {
                        Presented.Add(display);
                        continue;
                    }
                    Report("native sky draw layers are unavailable");
                }
                catch (Exception error)
                {
                    Report(error.Message);
                }
                display.Release();
            }
        }

        private static float ReadZ(int position) =>
            BitConverter.Int32BitsToSingle(Marshal.ReadInt32(_track + position + 8));

        private static void ReleasePresented()
        {
            foreach (Display display in Presented)
                display.Release();
            Presented.Clear();
        }

        internal static void Reset()
        {
            ReleasePresented();
            foreach (Display display in Displays.Values)
                display.Dispose();
            Displays.Clear();
            Targets.Clear();
            Brackets.Clear();
            BracketIdentities.Clear();
            _track = _bracketQueue = IntPtr.Zero;
            _generation = -1;
            _reports = 0;
        }

        private static void Report(string detail)
        {
            if (_reports++ < 8)
                ChartExtMod.Log.Warning("[ChartExt] native sky group presentation unavailable: " + detail);
        }

        private sealed class Display : IDisposable
        {
            private readonly Layer _body = new Layer(LayerKind.Body);
            private readonly Layer _shadow = new Layer(LayerKind.Shadow);
            private readonly Layer _left = new Layer(LayerKind.Bracket);
            private readonly Layer _right = new Layer(LayerKind.Bracket);

            internal bool TryPresent(Target target, float skyZ, float groundZ, float opacity)
            {
                bool alpha = target.AlphaGroup > 0;
                Vector3 shadowAxis = new Vector3(target.Axis.x, 0f, target.Axis.z);
                if (target.ShadowOnly)
                {
                    if (!_shadow.TryPrepare(target.Shadow.transform, AreaRenderer(target.Shadow), shadowAxis, groundZ, false, 1f))
                        return false;
                    _shadow.MuteSource();
                    return true;
                }
                if (!_body.TryPrepare(target.Body.transform, AreaRenderer(target.Body), target.Axis, skyZ, alpha, opacity) ||
                    !_shadow.TryPrepare(target.Shadow.transform, AreaRenderer(target.Shadow), shadowAxis, groundZ, alpha, opacity))
                    return false;
                if (target.BracketIndex >= 0)
                {
                    Transform left = Brackets[target.BracketIndex];
                    Transform right = Brackets[target.BracketIndex + 1];
                    if (!_left.TryPrepare(left, BracketRenderer(left), target.Axis, skyZ, alpha, opacity) ||
                        !_right.TryPrepare(right, BracketRenderer(right), target.Axis, skyZ, alpha, opacity))
                        return false;
                }
                _body.MuteSource();
                _shadow.MuteSource();
                _left.MuteSource();
                _right.MuteSource();
                if (opacity > 0f)
                {
                    _body.Show();
                    if (!target.NoShadow) _shadow.Show();
                    _left.Show();
                    _right.Show();
                }
                return true;
            }

            private static MeshRenderer AreaRenderer(SkySafeArea area)
            {
                IntPtr renderer = Marshal.ReadIntPtr(area.Pointer + NativeLayoutCatalog.SkySafeArea.MeshRenderer);
                return renderer == IntPtr.Zero ? null : new MeshRenderer(renderer);
            }

            private static MeshRenderer BracketRenderer(Transform root)
            {
                // SquareBracket contains its only renderer on the direct mesh child.
                return root.childCount == 1 ? root.GetChild(0).GetComponent<MeshRenderer>() : null;
            }

            internal void Release()
            {
                _body.Release();
                _shadow.Release();
                _left.Release();
                _right.Release();
            }

            public void Dispose()
            {
                _body.Dispose();
                _shadow.Dispose();
                _left.Dispose();
                _right.Dispose();
            }
        }

        private sealed class Layer : IDisposable
        {
            private readonly LayerKind _kind;
            private Transform _outer, _inner, _root, _meshTransform;
            private MeshRenderer _source, _renderer;
            private MeshFilter _filter;
            private Material _ownedBody;
            private MaterialPropertyBlock _properties;
            private Vector3 _axis;
            private bool _muted;

            internal Layer(LayerKind kind) => _kind = kind;

            internal bool TryPrepare(Transform root, MeshRenderer source, Vector3 axis, float landingZ,
                bool alpha, float opacity)
            {
                if (root == null || source == null || root.parent == null)
                    return false;
                if (!source.enabled || source.forceRenderingOff || !source.gameObject.activeInHierarchy)
                    return true;
                Transform sourceTransform = source.transform;
                if ((_kind != LayerKind.Bracket && sourceTransform != root) ||
                    (_kind == LayerKind.Bracket && sourceTransform.parent != root))
                    return false;
                var mesh = source.GetComponent<MeshFilter>()?.sharedMesh;
                Material material = source.sharedMaterial;
                if (mesh == null || mesh.subMeshCount != 1 || material == null)
                    return false;

                if (_outer == null)
                    Create(root.parent);
                if (_outer.parent != root.parent)
                    _outer.SetParent(root.parent, false);
                Vector3 position = root.localPosition;
                if (_kind == LayerKind.Bracket)
                    position = GroupPointFlight.Apply(position, landingZ, position.z - landingZ, axis);
                else
                {
                    _outer.localPosition = new Vector3(0f, 0f, landingZ);
                    if (!_axis.Equals(axis))
                    {
                        SetDepthBasis(axis, _outer, _inner);
                        _axis = axis;
                    }
                    position.z -= landingZ;
                }
                _root.localPosition = position;
                _root.localRotation = root.localRotation;
                _root.localScale = root.localScale;
                if (_kind == LayerKind.Bracket)
                {
                    _meshTransform.localPosition = sourceTransform.localPosition;
                    _meshTransform.localRotation = sourceTransform.localRotation;
                    _meshTransform.localScale = sourceTransform.localScale;
                }
                _properties.Clear();
                source.GetPropertyBlock(_properties);
                if (alpha && !SkyAreaOpacity.TryPrepareNativeLayer(material, _kind, ref _ownedBody,
                    _properties, opacity, out material))
                    return false;
                _filter.sharedMesh = mesh;
                _renderer.sharedMaterial = material;
                _renderer.SetPropertyBlock(_properties);
                _renderer.gameObject.layer = source.gameObject.layer;
                _renderer.renderingLayerMask = source.renderingLayerMask;
                _renderer.sortingLayerID = source.sortingLayerID;
                _renderer.sortingOrder = source.sortingOrder;
                _renderer.allowOcclusionWhenDynamic = source.allowOcclusionWhenDynamic;
                _renderer.shadowCastingMode = source.shadowCastingMode;
                _renderer.receiveShadows = source.receiveShadows;
                _renderer.lightProbeUsage = source.lightProbeUsage;
                _renderer.reflectionProbeUsage = source.reflectionProbeUsage;
                _renderer.motionVectorGenerationMode = source.motionVectorGenerationMode;
                _source = source;
                return true;
            }

            private void Create(Transform parent)
            {
                _outer = Child(parent, "IFCE Native Sky Draw");
                _inner = Child(_outer, "Depth Basis");
                _root = Child(_inner, "Source Pose");
                _meshTransform = _kind == LayerKind.Bracket ? Child(_root, "Bracket Mesh") : _root;
                _filter = _meshTransform.gameObject.AddComponent<MeshFilter>();
                _renderer = _meshTransform.gameObject.AddComponent<MeshRenderer>();
                _renderer.enabled = false;
                _properties = new MaterialPropertyBlock();
            }

            private static Transform Child(Transform parent, string name)
            {
                var child = new GameObject(name).transform;
                child.SetParent(parent, false);
                return child;
            }

            internal void MuteSource()
            {
                if (_source == null)
                    return;
                _source.forceRenderingOff = true;
                _muted = true;
            }

            internal void Show()
            {
                if (_muted)
                    _renderer.enabled = true;
            }

            internal void Release()
            {
                try
                {
                    if (_renderer != null && _renderer.enabled)
                        _renderer.enabled = false;
                }
                catch (Exception error) { Report(error.Message); }
                try
                {
                    if (_muted && _source != null)
                        _source.forceRenderingOff = false;
                }
                catch (Exception error) { Report(error.Message); }
                _muted = false;
                _source = null;
            }

            public void Dispose()
            {
                Release();
                if (_ownedBody != null)
                    UnityEngine.Object.Destroy(_ownedBody);
                VisualNoteObjectUtil.Destroy(_outer != null ? _outer.gameObject : null);
            }

            private static void SetDepthBasis(Vector3 axis, Transform outer, Transform inner)
            {
                // In the plane of the lateral shift and Z, the required map
                // has columns (1,0) and (lateral,axis.z). Two rotations and a
                // signed scale express that map without rewriting the native mesh.
                Vector3 lateral = new Vector3(axis.x, axis.y, 0f);
                float length = lateral.magnitude;
                if (length == 0f)
                {
                    outer.localRotation = inner.localRotation = Quaternion.identity;
                    outer.localScale = new Vector3(1f, 1f, axis.z);
                    return;
                }
                Vector3 across = lateral / length;
                Quaternion basis = Quaternion.LookRotation(Vector3.forward,
                    Vector3.Cross(Vector3.forward, across));
                float theta = 0.5f * Mathf.Atan2(2f * length, 1f - length * length - axis.z * axis.z);
                float x = Mathf.Cos(theta) + length * Mathf.Sin(theta);
                float z = axis.z * Mathf.Sin(theta);
                float stretch = Mathf.Sqrt(x * x + z * z);
                float phi = Mathf.Atan2(z, x);
                outer.localRotation = basis * Quaternion.AngleAxis(-phi * Mathf.Rad2Deg, Vector3.up);
                outer.localScale = new Vector3(stretch, 1f, axis.z / stretch);
                inner.localRotation = Quaternion.AngleAxis(theta * Mathf.Rad2Deg, Vector3.up) * Quaternion.Inverse(basis);
            }
        }
    }
}
