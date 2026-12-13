using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace InFalsusChartExt
{
    internal sealed class VisualTapNoteInstance : VisualNoteInstance
    {
        private static Il2Cppifapp.Game.Scenes.Game.Track.__c
            _tapPoolCallback;

        private Il2Cppifapp.Game.Scenes.Game.TapNote _note;
        private MeshRenderer _main;
        private OwnedTapAlpha _groupAlpha;

        internal VisualTapNoteInstance(
            VisualNoteDescriptor descriptor,
            in VisualTrackFrame frame)
        {
            Descriptor = descriptor;
            try
            {
                int width = VisualNoteObjectUtil.Width(descriptor);
                int lane = VisualNoteObjectUtil.Lane(descriptor);
                GameObject prefab = TapPrefab(
                    frame.TypedTrack,
                    (uint)lane,
                    width);
                if (prefab == null || prefab.Pointer == IntPtr.Zero)
                    throw new InvalidOperationException(
                        "native tap prefab is unavailable");
                GameObject = UnityEngine.Object.Instantiate(prefab);
                GameObject.name = "IFCE_VisualTap_" + descriptor.SourceId;
                Transform root = GameObject.transform;
                if (frame.NotesParent != null &&
                    frame.NotesParent.Pointer != IntPtr.Zero)
                    root.SetParent(frame.NotesParent, false);
                VisualNoteObjectUtil.CloneMaterials(
                    GameObject, OwnedMaterials);
                _note = GameObject.GetComponent<
                    Il2Cppifapp.Game.Scenes.Game.TapNote>();
                _main = _note != null ? _note.meshRenderer : null;
                if (_note == null || _main == null ||
                    _main.Pointer == IntPtr.Zero)
                    throw new InvalidOperationException(
                        "native tap component is unavailable");
                bool hasGroupAlpha = ChartExtState.HasGroupAlphaTarget(descriptor.TimingGroup);
                Material material = hasGroupAlpha ? _main.sharedMaterial : _main.material;
                _note._bMA = material;
                ApplyTapGuideSetting(GameObject, root, _note);
                if (hasGroupAlpha)
                    _groupAlpha = OwnedTapAlpha.Bind(GameObject, _main, material, OwnedMaterials,
                        lane == 0 || lane == 5);
                GameObject.SetActive(false);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal override void Update(in VisualTrackFrame frame)
        {
            if (GameObject == null || _note == null)
                return;
            double lead = frame.Lead(
                Descriptor.TimingGroup, Descriptor.StartMs);
            int width = VisualNoteObjectUtil.Width(Descriptor);
            int lane = VisualNoteObjectUtil.Lane(Descriptor);
            double distance = frame.Distance(lead);
            float normalized = NormalizedDistance(frame, distance);
            Transform root = GameObject.transform;
            if (lane >= 1 && lane <= 4)
            {
                root.localPosition = GroupPointFlight.Apply(
                    Descriptor.TimingGroup, new Vector3(
                        frame.GroundX(Descriptor, lane, width),
                        0f,
                        (float)distance),
                    0f, (float)distance);
                root.localRotation = frame.CenterRotation;
                root.localScale = new Vector3(
                    width * frame.CenterScale.x * VisualNoteObjectUtil.GroundScale(Descriptor),
                    2f * normalized + frame.CenterScale.y,
                    frame.CenterScale.z);
            }
            else if (lane == 0)
            {
                root.localPosition = GroupPointFlight.Apply(
                    Descriptor.TimingGroup, new Vector3(
                        frame.SideLeftPosition.x,
                        frame.SideLeftPosition.y,
                        frame.SideLeftPosition.z + (float)distance),
                    frame.SideLeftPosition.z, (float)distance);
                root.localRotation = frame.SideLeftRotation;
                root.localScale = new Vector3(
                    1.08f,
                    frame.SideScaleY,
                    2f * normalized + frame.SideScaleZ);
            }
            else if (lane == 5)
            {
                root.localPosition = GroupPointFlight.Apply(
                    Descriptor.TimingGroup, new Vector3(
                        frame.SideRightPosition.x,
                        frame.SideRightPosition.y,
                        frame.SideRightPosition.z + (float)distance),
                    frame.SideRightPosition.z, (float)distance);
                root.localRotation = frame.SideRightRotation;
                root.localScale = new Vector3(
                    1.08f,
                    frame.SideScaleY,
                    2f * normalized + frame.SideScaleZ);
            }
            else
            {
                return;
            }
            float alpha = frame.Alpha(
                lead, Descriptor.Lifetime == VisualNoteLifetime.NoClip);
            _note._ybA(_groupAlpha.Apply(_note, Descriptor.TimingGroup, frame.NowMs, alpha));
            if (!GameObject.activeSelf)
                GameObject.SetActive(true);
        }

        internal static GameObject TapPrefab(
            Il2Cppifapp.Game.Scenes.Game.Track track,
            uint lane,
            int width)
        {
            if (track == null || track.Pointer == IntPtr.Zero)
                return null;
            if (lane == 0)
                return track.sideNotePrefab;
            if (lane == 5)
                return track.sideNoteAltPrefab;
            return width > 1
                ? track.noteSpanPrefab
                : track.notePrefab;
        }

        internal static float NormalizedDistance(
            in VisualTrackFrame frame,
            double distance)
        {
            return (float)(
                Math.Abs(distance) /
                Math.Max(Math.Abs(frame.BaseSpeed), 1e-6));
        }

        internal static float TapState(float normalized)
        {
            float t = Mathf.Clamp01((1f - normalized) / 0.1f);
            return (4f - 2f * t) * t * t;
        }

        private static void ApplyTapGuideSetting(
            GameObject gameObject,
            Transform root,
            Il2Cppifapp.Game.Scenes.Game.TapNote note)
        {
            try
            {
                _tapPoolCallback ??= new
                    Il2Cppifapp.Game.Scenes.Game.Track.__c();
                var tuple = new Il2CppSystem.ValueTuple<
                    GameObject,
                    Transform,
                    Il2Cppifapp.Game.Scenes.Game.TapNote>(
                        gameObject, root, note);
                _tapPoolCallback._LBA(tuple);
            }
            catch { }
        }
    }

    /// <summary>Opacity applied to the verified renderers of one owned Tap.</summary>
    internal struct OwnedTapAlpha
    {
        private const string VerifiedTapGameAssembly =
            "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private readonly MeshRenderer _renderer;
        private readonly Material _material;
        private readonly Shader _shader;
        private readonly Guide[] _guides;
        private float _guideOpacity;

        private OwnedTapAlpha(MeshRenderer renderer, Material material, Guide[] guides)
        {
            _renderer = renderer;
            _material = material;
            _shader = material.shader;
            _guides = guides;
            _guideOpacity = 1f;
        }

        internal static OwnedTapAlpha Bind(GameObject root, MeshRenderer renderer,
            Material material, System.Collections.Generic.List<Material> owned, bool side = false)
        {
            try
            {
                if (!string.Equals(BuildProfile.Current?.GameAssemblyHash, VerifiedTapGameAssembly,
                        StringComparison.OrdinalIgnoreCase) ||
                    SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11 ||
                    !MatchesLayer(renderer, material, owned))
                    return default;

                var renderers = root.GetComponentsInChildren<Renderer>(true);
                if (renderers == null || renderers.Length != (side ? 3 : 1))
                    return default;
                if (!side)
                    return renderers[0] == renderer ? new OwnedTapAlpha(renderer, material, null) : default;

                var guides = new Guide[2];
                int count = 0;
                bool foundBody = false;
                foreach (Renderer part in renderers)
                {
                    if (part == renderer)
                    {
                        foundBody = true;
                        continue;
                    }
                    var guide = part?.TryCast<MeshRenderer>();
                    var guideMaterial = guide?.sharedMaterial;
                    if (count == guides.Length || guideMaterial == material ||
                        !MatchesLayer(guide, guideMaterial, owned))
                        return default;
                    guides[count++] = new Guide(guide, guideMaterial);
                }
                return foundBody && count == guides.Length
                    ? new OwnedTapAlpha(renderer, material, guides) : default;
            }
            catch { return default; }
        }

        internal float Apply(Il2Cppifapp.Game.Scenes.Game.TapNote note, int group, double authoredMs, float alpha)
        {
            if (_material == null)
                return alpha;
            try
            {
                float factor = ChartExtState.GroupAlphaAt(group, authoredMs);
                if (factor == 1f && _guideOpacity == 1f)
                    return alpha;
                var pipeline = GraphicsSettings.currentRenderPipeline;
                if (pipeline != null && pipeline.name == "URP-Performant" &&
                    _renderer != null && _renderer.sharedMaterial == _material &&
                    note._bMA == _material && !_renderer.HasPropertyBlock() &&
                    _material.shader == _shader && _material.renderQueue == 3001 &&
                    ApplyGuides(factor))
                    return alpha * factor;
            }
            catch { }
            RestoreGuides();
            return alpha;
        }

        private bool ApplyGuides(float opacity)
        {
            if (_guides == null)
                return true;
            foreach (Guide guide in _guides)
                if (!guide.IsBound)
                    return false;
            if (_guideOpacity == opacity)
                return true;

            // Until the two writes complete, treat both layers as needing a
            // reset if the renderer changes or either write fails.
            _guideOpacity = -1f;
            foreach (Guide guide in _guides)
                guide.Write(opacity);
            _guideOpacity = opacity;
            return true;
        }

        private void RestoreGuides()
        {
            if (_guides == null || _guideOpacity == 1f)
                return;
            try
            {
                foreach (Guide guide in _guides)
                    guide.Restore();
                _guideOpacity = 1f;
            }
            catch { }
        }

        private readonly struct Guide
        {
            private readonly MeshRenderer _renderer;
            private readonly Material _material;
            private readonly Shader _shader;
            private readonly Color _baseColor;

            internal Guide(MeshRenderer renderer, Material material)
            {
                _renderer = renderer;
                _material = material;
                _shader = material.shader;
                _baseColor = material.GetColor("_BaseColor");
            }

            internal bool IsBound => _renderer != null && _material != null &&
                _renderer.sharedMaterial == _material && _material.shader == _shader &&
                _material.renderQueue == 3001 && !_renderer.HasPropertyBlock();

            internal void Write(float opacity)
            {
                Color color = _baseColor;
                color.a *= opacity;
                _material.SetColor("_BaseColor", color);
            }

            internal void Restore()
            {
                if (_material != null && _material.shader == _shader)
                    _material.SetColor("_BaseColor", _baseColor);
            }
        }

        private static bool MatchesLayer(MeshRenderer renderer, Material material,
            System.Collections.Generic.List<Material> owned)
        {
            if (renderer == null || material == null || renderer.gameObject.layer != 7 ||
                renderer.HasPropertyBlock())
                return false;
            bool isOwned = false;
            foreach (Material clone in owned)
                if (clone == material)
                {
                    isOwned = true;
                    break;
                }
            if (!isOwned)
                return false;
            var slots = renderer.sharedMaterials;
            Shader shader = material.shader;
            return slots != null && slots.Length == 1 && slots[0] == material &&
                shader != null && shader.name == "Universal Render Pipeline/Unlit" &&
                material.passCount == 4 && material.FindPass("Unlit") >= 0 &&
                material.renderQueue == 3001 &&
                material.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") &&
                !material.IsKeywordEnabled("_ALPHATEST_ON") &&
                !material.IsKeywordEnabled("_ALPHAMODULATE_ON") &&
                material.HasProperty("_BaseColor") && material.GetFloat("_Surface") == 1f &&
                material.GetFloat("_ZWrite") == 0f && material.GetFloat("_AlphaClip") == 0f &&
                material.GetFloat("_SrcBlend") == (float)BlendMode.SrcAlpha &&
                material.GetFloat("_DstBlend") == (float)BlendMode.OneMinusSrcAlpha &&
                material.GetFloat("_SrcBlendAlpha") == (float)BlendMode.One &&
                material.GetFloat("_DstBlendAlpha") == (float)BlendMode.OneMinusSrcAlpha &&
                !material.GetShaderPassEnabled("DepthOnly") &&
                !material.GetShaderPassEnabled("ShadowCaster") &&
                !material.GetShaderPassEnabled("MotionVectors");
        }
    }

    internal sealed class VisualFlickNoteInstance : VisualNoteInstance
    {
        private IFCEFlickNoteV3 _flick;
        private MeshRenderer _backingRenderer;
        private readonly OwnedFlickOpacity _groupOpacity;
        private Quaternion _rootRotation;
        private Vector3 _rootScale;

        internal VisualFlickNoteInstance(
            VisualNoteDescriptor descriptor,
            in VisualTrackFrame frame, bool applyGroupOpacity = true)
        {
            Descriptor = descriptor;
            try
            {
                int direction = (int)((descriptor.Flags >> 8) & 0xFF);
                GameObject prefab = direction == 16
                    ? frame.TypedTrack.flickLeftNotePrefab
                    : frame.TypedTrack.flickRightNotePrefab;
                if (prefab == null || prefab.Pointer == IntPtr.Zero)
                    throw new InvalidOperationException(
                        "native flick prefab is unavailable");
                GameObject = UnityEngine.Object.Instantiate(prefab);
                GameObject.name =
                    "IFCE_VisualFlick_" + descriptor.SourceId;
                Transform root = GameObject.transform;
                _rootRotation = root.localRotation;
                _rootScale = root.localScale;
                Transform parent = frame.NotesParent;
                if (parent == null || parent.Pointer == IntPtr.Zero)
                    parent = frame.CameraParent;
                if (parent != null && parent.Pointer != IntPtr.Zero)
                    root.SetParent(parent, false);
                VisualNoteObjectUtil.CloneMaterials(
                    GameObject, OwnedMaterials);
                _flick = GameObject.GetComponent<IFCEFlickNoteV3>();
                if (_flick == null || _flick.Pointer == IntPtr.Zero)
                    throw new InvalidOperationException(
                        "native flick component is unavailable");
                _backingRenderer = _flick.backingMeshRenderer;
                if (applyGroupOpacity && ChartExtState.HasGroupAlphaTarget(descriptor.TimingGroup))
                    _groupOpacity = OwnedFlickOpacity.Bind(GameObject);
                GameObject.SetActive(false);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal override void Update(in VisualTrackFrame frame)
        {
            if (GameObject == null || _flick == null)
                return;
            double lead = frame.Lead(
                Descriptor.TimingGroup, Descriptor.StartMs);
            bool left = ((Descriptor.Flags >> 8) & 0xFF) == 16;
            float edge = (float)Descriptor.StartCenter +
                (left
                    ? -(float)Descriptor.StartWidth * 0.5f
                    : (float)Descriptor.StartWidth * 0.5f);
            float x = (edge - 0.5f) * frame.TrackWidth +
                      frame.RestPosition.x;
            Transform root = GameObject.transform;
            float targetY = float.IsNaN(Descriptor.VisualY)
                ? frame.RestPosition.y
                : frame.VisualYToWorld(Descriptor.VisualY);
            float depth = (float)frame.Distance(lead);
            float angleX = Descriptor.TrajectoryAngleX / 10f;
            float angleY = Descriptor.TrajectoryAngleY / 10f;
            if (angleX == 0f && angleY == 0f &&
                ChartExtState.TimingGroupAngles.TryGetValue(Descriptor.TimingGroup, out var angles))
            {
                angleX = angles.AngleX / 10f;
                angleY = angles.AngleY / 10f;
            }
            Vector3 position = new Vector3(x, targetY, frame.RestPosition.z + depth);
            // Rotate the approach offset around the authored landing point.
            // Positive X lifts the far-side path; positive Y moves it left.
            Vector3 offset = position - new Vector3(
                x, targetY, frame.RestPosition.z);
            if (angleX != 0f)
            {
                float radians = angleX * Mathf.Deg2Rad;
                float cos = Mathf.Cos(radians);
                float sin = Mathf.Sin(radians);
                offset = new Vector3(
                    offset.x,
                    offset.y * cos + offset.z * sin,
                    -offset.y * sin + offset.z * cos);
            }
            if (angleY != 0f)
            {
                float radians = angleY * Mathf.Deg2Rad;
                float cos = Mathf.Cos(radians);
                float sin = Mathf.Sin(radians);
                offset = new Vector3(
                    offset.x * cos - offset.z * sin,
                    offset.y,
                    offset.x * sin + offset.z * cos);
            }
            root.localPosition = new Vector3(
                x, targetY, frame.RestPosition.z) + offset;
            root.localRotation = _rootRotation;
            root.localScale = _rootScale;
            float widthFactor = (float)Descriptor.StartWidth;
            float opacity = _groupOpacity == null ? 1f : ChartExtState.GroupAlphaAt(Descriptor.TimingGroup, frame.NowMs);
            if (opacity == 0f)
            {
                GameObject.SetActive(false);
                return;
            }
            float fade = frame.Alpha(lead, Descriptor.Lifetime == VisualNoteLifetime.NoClip);
            _flick._N(widthFactor, fade);
            _groupOpacity?.Apply(fade, opacity, hasShadow: false);
            if (!GameObject.activeSelf)
                GameObject.SetActive(true);
            if (!float.IsNaN(Descriptor.VisualY) &&
                _backingRenderer != null &&
                !VisualSpawnTiming.IsBoundsVisible(
                    _backingRenderer.bounds))
                GameObject.SetActive(false);
        }
    }

    internal sealed class VisualHoldNoteInstance : VisualNoteInstance
    {
        private static Il2Cppifapp.Game.Scenes.Game.Track.__c
            _holdPoolCallback;

        private Il2Cppifapp.Game.Scenes.Game.HoldNoteV2 _hold;
        private Vector3 _baseScale;
        private MeshRenderer _frontRenderer;
        private MeshRenderer _middleRenderer;
        private MeshRenderer _backRenderer;
        private readonly SignedHoldVisualPath _path;
        private readonly bool _previewWhole;
        private OwnedHoldContinuousMesh _front, _middle, _back;
        private CopiedHoldLayout _layout;
        private readonly OwnedHoldOpacity _opacity;
        private static readonly int NonHeldMapProperty =
            Shader.PropertyToID("_NonHeldMap");
        private static readonly int HeldMapProperty =
            Shader.PropertyToID("_HeldMap");
        private static readonly int HeldBoostedMapProperty =
            Shader.PropertyToID("_HeldBoostedMap");

        internal VisualHoldNoteInstance(
            VisualNoteDescriptor descriptor,
            in VisualTrackFrame frame,
            SignedHoldVisualPath path,
            bool previewWhole = false)
        {
            Descriptor = descriptor;
            _path = path ?? throw new ArgumentNullException(nameof(path));
            _previewWhole = previewWhole;
            try
            {
                int lane = VisualNoteObjectUtil.Lane(descriptor);
                GameObject prefab = lane == 0
                    ? frame.TypedTrack.sideHoldNotePrefab
                    : lane == 5
                        ? frame.TypedTrack.sideHoldNoteAltPrefab
                        : frame.TypedTrack.holdNotePrefab;
                if (prefab == null || prefab.Pointer == IntPtr.Zero)
                    throw new InvalidOperationException(
                        "native hold prefab is unavailable");
                GameObject = UnityEngine.Object.Instantiate(prefab);
                GameObject.name =
                    "IFCE_VisualHold_" + descriptor.SourceId;
                Transform root = GameObject.transform;
                _baseScale = root.localScale;
                if (frame.NotesParent != null &&
                    frame.NotesParent.Pointer != IntPtr.Zero)
                    root.SetParent(frame.NotesParent, false);
                VisualNoteObjectUtil.CloneMaterials(
                    GameObject, OwnedMaterials);
                _hold = GameObject.GetComponent<
                    Il2Cppifapp.Game.Scenes.Game.HoldNoteV2>();
                if (_hold == null || _hold.Pointer == IntPtr.Zero)
                    throw new InvalidOperationException(
                        "native hold component is unavailable");
                // Our complete copy owns preparation and updates. The cloned
                // component must not later run its native Start/_bZ lifecycle.
                _hold.enabled = false;
                _frontRenderer = _hold.frontMeshRenderer;
                _middleRenderer = _hold.middleMeshRenderer;
                _backRenderer = _hold.backMeshRenderer;
                ApplyHoldGuideSetting(GameObject, root, _hold);
                if (!FreeGround.IsBound(descriptor)) PrepareNoInputAppearance();
                int slabs = path.Directions.Length;
                _front = new OwnedHoldContinuousMesh(_hold.meshFrontFilter, _frontRenderer, true, null, slabs);
                _middle = new OwnedHoldContinuousMesh(_hold.meshMiddleFilter, _middleRenderer, false, null, slabs);
                _back = new OwnedHoldContinuousMesh(_hold.meshBackFilter, _backRenderer, false, _hold.originalBackMesh, slabs);
                _layout = new CopiedHoldLayout(_front.Length, _middle.Length, _back.Length, _hold.repeatMultiplier);
                if (ChartExtState.HasGroupAlphaTarget(descriptor.TimingGroup))
                    _opacity = OwnedHoldOpacity.TryBindOwned(GameObject, _frontRenderer,
                        _middleRenderer, _backRenderer, OwnedMaterials);
                GameObject.SetActive(false);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal override void Update(in VisualTrackFrame frame)
        {
            if (GameObject == null || _hold == null)
                return;
            double startLead = frame.Lead(
                Descriptor.TimingGroup, Descriptor.StartMs);
            int lane = VisualNoteObjectUtil.Lane(Descriptor);
            int width = VisualNoteObjectUtil.Width(Descriptor);
            Transform root = GameObject.transform;
            float headDepth = (float)frame.Distance(startLead);
            float landingZ;
            if (lane >= 1 && lane <= 4)
            {
                root.localPosition = new Vector3(
                    frame.GroundX(Descriptor, lane, width),
                    0f,
                    headDepth);
                landingZ = 0f;
                root.localRotation = frame.HoldRotation;
                var scale = _baseScale;
                scale.x *= VisualNoteObjectUtil.GroundScale(Descriptor);
                root.localScale = scale;
            }
            else if (lane == 0)
            {
                root.localPosition = new Vector3(
                    frame.SideLeftPosition.x,
                    frame.SideLeftPosition.y,
                    frame.SideLeftPosition.z + headDepth);
                landingZ = frame.SideLeftPosition.z;
                root.localRotation = frame.SideLeftRotation;
                root.localScale = _baseScale;
            }
            else if (lane == 5)
            {
                root.localPosition = new Vector3(
                    frame.SideRightPosition.x,
                    frame.SideRightPosition.y,
                    frame.SideRightPosition.z + headDepth);
                landingZ = frame.SideRightPosition.z;
                root.localRotation = frame.SideRightRotation;
                root.localScale = _baseScale;
            }
            else
            {
                return;
            }

            Vector3? flightAxis = null;
            Transform trackParent = null;
            if (GroupPointFlight.TryGetAxis(Descriptor.TimingGroup, out Vector3 axis) &&
                (trackParent = root.parent) != null)
            {
                root.localPosition = GroupPointFlight.Apply(root.localPosition, landingZ, headDepth, axis);
                flightAxis = axis;
            }

            double total = _path.Length * Math.Abs(frame.Scale);
            if (!double.IsFinite(total) || total > float.MaxValue)
                throw new InvalidOperationException("Owned Hold visual length is invalid");
            double consumed = _previewWhole || Descriptor.Lifetime == VisualNoteLifetime.NoClip ? 0 :
                _path.ConsumedAt(frame.NowMs) * Math.Abs(frame.Scale);
            float progress = (float)Math.Clamp(consumed / Math.Max(total, _layout.FrontLength), 0, 1);
            double repeatDepth = PracticeRuntime.ScrollFor(frame.TypedTrack)?.Depth ?? frame.DepthFactor;
            bool held = !_previewWhole && FreeGround.IsBound(Descriptor) && frame.NowMs >= Descriptor.StartMs &&
                IsHoldActive(Descriptor.SourceId, (int)Descriptor.StartMs, frame.NowMs);
            ApplyFreeHoldState(held);
            _layout.SetVisual((float)total, (float)repeatDepth, progress, held, width);
            _front.Update(_layout.Front, _path, frame.Scale, false, 0, 0, trackParent, flightAxis);
            _middle.Update(_layout.Middle, _path, frame.Scale, false, 0, 0, trackParent, flightAxis);
            _back.Update(_layout.Back, _path, frame.Scale, true, _layout.Repeat, _layout.ConsumedRepeat, trackParent, flightAxis);
            _opacity?.Apply(ChartExtState.GroupAlphaAt(Descriptor.TimingGroup, frame.NowMs));
            if (!GameObject.activeSelf)
                GameObject.SetActive(true);
        }

        internal override void Dispose()
        {
            try { _front?.Dispose(); } finally
            {
                try { _middle?.Dispose(); } finally
                {
                    try { _back?.Dispose(); } finally { _front = _middle = _back = null; _layout = null; base.Dispose(); }
                }
            }
        }


        private static unsafe bool IsHoldActive(
            long id, int startMs, double now)
        {
            try
            {
                Il2Cppifapp.Game.LogicalNotePlayer player =
                    Il2Cppifapp.Game.LogicalNotePlayer._Qe;
                Il2Cpp_b._T compiled = player?._ve;
                if (compiled == null ||
                    compiled.Pointer == IntPtr.Zero)
                    return false;
                var records = compiled._XC;
                if (records == null ||
                    records.Pointer == IntPtr.Zero ||
                    !records.ContainsKey(id))
                    return false;
                Il2CppSystem.Memory<Il2Cpp_K._cH> memory =
                    records[id];
                if (memory._object == null ||
                    memory._object.Pointer == IntPtr.Zero)
                    return false;
                int count = memory._length;
                if (count <= 0 || count > 100000)
                    return false;
                IntPtr arrayObject = memory._object.Pointer;
                int slice = memory._index;
                int arrayLength = Marshal.ReadInt32(
                    arrayObject +
                    NativeLayoutCatalog.ArrayLengthOffset);
                if (slice < 0 || slice + count > arrayLength)
                    return false;
                double best = double.NegativeInfinity;
                byte latest = ChartExtState.JudgeNone;
                for (int r = 0; r < count; r++)
                {
                    byte* record = InteropUtil.RecordPointer(
                        arrayObject, slice, r);
                    double relative =
                        BitConverter.Int64BitsToDouble(
                            *(long*)(record +
                                NativeLayoutCatalog.Record
                                    .RelativeTime));
                    if (double.IsNaN(relative) ||
                        double.IsInfinity(relative))
                        continue;
                    if (startMs + relative > now ||
                        relative <= best)
                        continue;
                    best = relative;
                    latest = *(record +
                        NativeLayoutCatalog.Record.Judgment);
                }
                return latest >= ChartExtState.JudgeNearEarly;
            }
            catch
            {
                return false;
            }
        }

        private bool _lastHeld;
        private void ApplyFreeHoldState(bool held)
        {
            if (_lastHeld == held) return;
            _lastHeld = held;
            int value = held ? 1 : 0;
            _frontRenderer.sharedMaterial.SetInt("_Held", value);
            _middleRenderer.sharedMaterial.SetInt("_Held", value);
            _backRenderer.sharedMaterial.SetInt("_Held", value);
        }

        private void PrepareNoInputAppearance()
        {
            if (Descriptor.Lifetime != VisualNoteLifetime.NoInput)
                return;
            CopyNonHeldMaps(_frontRenderer);
            CopyNonHeldMaps(_middleRenderer);
            CopyNonHeldMaps(_backRenderer);
        }

        private static void CopyNonHeldMaps(MeshRenderer renderer)
        {
            Material material = renderer?.sharedMaterial;
            if (material == null || material.Pointer == IntPtr.Zero)
                return;
            Texture nonHeld = material.GetTexture(NonHeldMapProperty);
            if (nonHeld == null || nonHeld.Pointer == IntPtr.Zero)
                return;
            if (material.HasProperty(HeldMapProperty))
                material.SetTexture(HeldMapProperty, nonHeld);
            if (material.HasProperty(HeldBoostedMapProperty))
                material.SetTexture(
                    HeldBoostedMapProperty, nonHeld);
        }

        private static void ApplyHoldGuideSetting(
            GameObject gameObject,
            Transform root,
            Il2Cppifapp.Game.Scenes.Game.HoldNoteV2 note)
        {
            try
            {
                _holdPoolCallback ??= new
                    Il2Cppifapp.Game.Scenes.Game.Track.__c();
                var tuple = new Il2CppSystem.ValueTuple<
                    GameObject,
                    Transform,
                    Il2Cppifapp.Game.Scenes.Game.HoldNoteV2>(
                        gameObject, root, note);
                _holdPoolCallback._MBA(tuple);
            }
            catch { }
        }
    }

    internal sealed class VisualBombNoteInstance : VisualNoteInstance
    {
        private Il2Cppifapp.Game.Scenes.Game.TapNote _note;
        private Material _ownedMaterial;
        private OwnedTapAlpha _groupAlpha;

        internal VisualBombNoteInstance(
            VisualNoteDescriptor descriptor,
            in VisualTrackFrame frame)
        {
            Descriptor = descriptor;
            try
            {
                int width = VisualNoteObjectUtil.Width(descriptor);
                int lane = VisualNoteObjectUtil.Lane(descriptor);
                GameObject prefab = VisualTapNoteInstance.TapPrefab(
                    frame.TypedTrack,
                    (uint)lane,
                    width);
                if (prefab == null || prefab.Pointer == IntPtr.Zero)
                    throw new InvalidOperationException(
                        "native bomb visual prefab is unavailable");
                GameObject = UnityEngine.Object.Instantiate(prefab);
                GameObject.name =
                    "IFCE_VisualBomb_" + descriptor.SourceId;
                Transform root = GameObject.transform;
                if (frame.NotesParent != null &&
                    frame.NotesParent.Pointer != IntPtr.Zero)
                    root.SetParent(frame.NotesParent, false);
                _note = GameObject.GetComponent<
                    Il2Cppifapp.Game.Scenes.Game.TapNote>();
                if (_note == null ||
                    !BombSkinRuntime.TryConfigureStandaloneVisual(
                        GameObject, root, _note,
                        out _ownedMaterial))
                    throw new InvalidOperationException(
                        "native bomb visual material is unavailable");
                OwnedMaterials.Add(_ownedMaterial);
                if (ChartExtState.HasGroupAlphaTarget(descriptor.TimingGroup))
                {
                    bool side = lane == 0 || lane == 5;
                    MeshRenderer main = _note.meshRenderer;
                    if (side)
                        VisualNoteObjectUtil.CloneMaterials(GameObject, OwnedMaterials, main);
                    _groupAlpha = OwnedTapAlpha.Bind(GameObject, main, _ownedMaterial, OwnedMaterials, side);
                }
                GameObject.SetActive(false);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal override void Update(in VisualTrackFrame frame)
        {
            if (GameObject == null || _note == null)
                return;
            double lead = frame.Lead(
                Descriptor.TimingGroup, Descriptor.StartMs);
            int width = VisualNoteObjectUtil.Width(Descriptor);
            int lane = VisualNoteObjectUtil.Lane(Descriptor);
            double distance = frame.Distance(lead);
            float normalized =
                VisualTapNoteInstance.NormalizedDistance(
                    in frame, distance);
            float state =
                Descriptor.Lifetime == VisualNoteLifetime.NoClip
                    ? 1f
                    : VisualTapNoteInstance.TapState(normalized);
            Transform root = GameObject.transform;
            if (lane >= 1 && lane <= 4)
            {
                root.localPosition = GroupPointFlight.Apply(
                    Descriptor.TimingGroup, new Vector3(
                        frame.GroundX(Descriptor, lane, width),
                        0f,
                        (float)distance),
                    0f, (float)distance);
                root.localRotation = frame.CenterRotation;
                root.localScale = new Vector3(
                    width * frame.CenterScale.x * VisualNoteObjectUtil.GroundScale(Descriptor),
                    2f * normalized + frame.CenterScale.y,
                    frame.CenterScale.z);
            }
            else if (lane == 0)
            {
                root.localPosition = GroupPointFlight.Apply(
                    Descriptor.TimingGroup, new Vector3(
                        frame.SideLeftPosition.x,
                        frame.SideLeftPosition.y,
                        frame.SideLeftPosition.z + (float)distance),
                    frame.SideLeftPosition.z, (float)distance);
                root.localRotation = frame.SideLeftRotation;
                root.localScale = new Vector3(
                    1.08f,
                    frame.SideScaleY,
                    2f * normalized + frame.SideScaleZ);
            }
            else if (lane == 5)
            {
                root.localPosition = GroupPointFlight.Apply(
                    Descriptor.TimingGroup, new Vector3(
                        frame.SideRightPosition.x,
                        frame.SideRightPosition.y,
                        frame.SideRightPosition.z + (float)distance),
                    frame.SideRightPosition.z, (float)distance);
                root.localRotation = frame.SideRightRotation;
                root.localScale = new Vector3(
                    1.08f,
                    frame.SideScaleY,
                    2f * normalized + frame.SideScaleZ);
            }
            else
            {
                return;
            }
            _note._ybA(_groupAlpha.Apply(_note, Descriptor.TimingGroup, frame.NowMs, state));
            if (!GameObject.activeSelf)
                GameObject.SetActive(true);
        }

    }
}
