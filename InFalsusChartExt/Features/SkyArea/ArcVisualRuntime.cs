using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// Independent 3D visual for the internal judged arc syntax. Native type-5
    /// notes retain judgement, records and scoring; their ordinary skins are
    /// removed from the spawn list by IndependentVisualSpawnFilter.
    /// </summary>
    internal static class ArcVisualRuntime
    {
        private const int Samples = 24;
        private const int CrossSides = 4;
        private const float WidthFraction = 0.10f;
        private const float GroundY = -0.2f;
        private const float SkyY = 1f;
        private const int MinimumDurationMs = 1;
        private const float LengthEpsilon = 1e-6f;
        private const int EaseB = 7;
        private const uint DefaultArcRgba = 0x9178AA7Du;

        private sealed class ArcInfo
        {
            public double Start, End;
            public int Index;
            public ChartExtState.ArcEntry Entry;
            public bool KeepRearSegment;
        }

        private sealed class Visual
        {
            public GameObject GameObject;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public GameObject ShadowGameObject;
            public MeshFilter ShadowFilter;
            public MeshRenderer ShadowRenderer;
            public Material ShadowMaterial;
            public MaterialPropertyBlock ShadowAlphaBlock;
            public bool SupportsGroupAlpha;
            public float LastShadowAlpha = 1f;
            public Il2Cppifapp.Game.Scenes.Game.SkySafeArea BandArea;
            public Il2Cppifapp.Game.Scenes.Game.SkySafeArea ShadowArea;
            public Mesh Mesh;
            public Mesh ShadowMesh;
            public readonly List<Material> OwnedMaterials =
                new List<Material>(2);
            public Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<Vector3> Vertices;
            public Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<Color> Colors;
            public Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<Vector2> Uvs;
            public Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<int> Triangles;
            public Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<Vector3> ShadowVertices;
            public Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<Color> ShadowColors;
            public Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<Vector2> ShadowUvs;
            public Vector3[] Centers;
            public Vector3[] ShadowCenters;
            public int SampleCount;
            public double PathStart = double.NaN;
            public double PathEnd = double.NaN;
            public float ZScale = float.NaN;
            public Vector3 FlightAxis;
            public double ShadowPathStart = double.NaN;
            public double ShadowPathEnd = double.NaN;
            public float ShadowZScale = float.NaN;
        }

        private static SkyVisualWindowIndex _windows;
        private static readonly List<int> Candidates = new List<int>();
        private static readonly Dictionary<int, double> Clocks = new Dictionary<int, double>();
        private static readonly List<ArcInfo> Arcs =
            new List<ArcInfo>();
        private static readonly Dictionary<int, Visual> Assigned =
            new Dictionary<int, Visual>();
        private static readonly HashSet<int> Seen =
            new HashSet<int>();
        private static readonly List<int> Dead =
            new List<int>();
        private static readonly Stack<Visual> Pool =
            new Stack<Visual>();
        private static IntPtr _track, _parent;
        private static int _generation = -1;
        private static IReadOnlyList<ChartExtState.ArcEntry> _source;
        private static int _errors;
        private static int _logs;
        private static readonly int ShadowColorId = Shader.PropertyToID("_Color");

        private static int DurationOf(ChartExtState.ArcEntry entry)
            => entry.DurationMs > 0
                ? entry.DurationMs
                : MinimumDurationMs;

        internal static void Tick(
            Il2Cppifapp.Game.Scenes.Game.Track track, IReadOnlyList<ChartExtState.ArcEntry> preview = null)
        {
            if (!BuildProfile.Supports(NativeCapability.VisualNotes))
                return;
            try
            {
                if (!EnsureChart(track, preview ?? ChartExtState.ArcEntries))
                    return;
                if (!VisualTrackFrame.TryCapture(
                        track, out VisualTrackFrame frame))
                    return;
                double now = frame.NowMs;
                if (!double.IsFinite(now))
                    return;

                Seen.Clear();
                Candidates.Clear();
                Clocks.Clear();
                double rear = Math.Max(frame.NoClipTailMs, frame.MaxLeadMs);
                for (int clock = 0; clock < _windows.ClockCount; clock++)
                {
                    int group = _windows.ClockAt(clock);
                    double position = IndependentVisualClock.VisualTimeMs(group, now);
                    Clocks.Add(group, position);
                    // The index is half-open. The exact per-object check below is inclusive.
                    _windows.Query(clock, position, frame.MaxLeadMs + 0.001, rear + 0.001, Candidates);
                }
                Candidates.Sort();
                foreach (int i in Candidates)
                {
                    ArcInfo info = Arcs[i];
                    if (!TryResolveMotion(
                            info, frame, now,
                            out ContinuousVisualMotion motion,
                            out bool visible))
                        continue;
                    if (!visible)
                        continue;
                    if (!info.Entry.NoClip &&
                        SceneControlRuntime.IsTimingGroupHidden(
                            info.Entry.TimingGroup))
                        continue;
                    if (!Assigned.TryGetValue(info.Index, out Visual visual))
                    {
                        visual = Acquire(frame.TypedTrack);
                        if (visual == null)
                            continue;
                        try
                        {
                            BuildMesh(visual);
                        }
                        catch
                        {
                            Release(visual);
                            throw;
                        }
                        Assigned[info.Index] = visual;
                    }
                    Seen.Add(info.Index);
                    Update(
                        visual, info.Entry,
                        info.KeepRearSegment,
                        frame, now, motion);
                }

                Dead.Clear();
                foreach (KeyValuePair<int, Visual> pair in Assigned)
                    if (!Seen.Contains(pair.Key))
                        Dead.Add(pair.Key);
                for (int i = 0; i < Dead.Count; i++)
                {
                    int index = Dead[i];
                    if (Assigned.TryGetValue(index, out Visual visual))
                    {
                        Assigned.Remove(index);
                        Release(visual);
                    }
                }
            }
            catch (Exception e)
            {
                if (_errors++ < 20)
                    ChartExtMod.Log.Error(
                        "[ChartExt] arc visual tick failed: " + e);
            }
        }

        internal static void ResetForChartSwitch()
        {
            ReleaseAll();
            _windows = null; Candidates.Clear(); Clocks.Clear();
            Arcs.Clear();
            Seen.Clear();
            Dead.Clear();
            while (Pool.Count > 0)
                DestroyVisual(Pool.Pop());
            _generation = -1;
            _source = null;
            _track = _parent = IntPtr.Zero;
        }

        private static bool EnsureChart(
            Il2Cppifapp.Game.Scenes.Game.Track track, IReadOnlyList<ChartExtState.ArcEntry> source)
        {
            if (track == null || track.Pointer == IntPtr.Zero)
                return false;
            if (source.Count == 0 && Arcs.Count == 0)
                return false;
            int generation = ChartExtState.ChartGeneration;
            Transform parent = track.notesContainer ?? track.transform;
            if (parent == null) return false;
            if (_track != track.Pointer || _parent != parent.Pointer)
            {
                ResetForChartSwitch();
                _track = track.Pointer;
                _parent = parent.Pointer;
            }
            if (_generation == generation && ReferenceEquals(_source, source))
                return Arcs.Count > 0;

            ReleaseAll();
            _windows = null; Candidates.Clear(); Clocks.Clear();
            Arcs.Clear();
            for (int i = 0; i < source.Count; i++)
            {
                ChartExtState.ArcEntry entry =
                    source[i];
                Arcs.Add(new ArcInfo
                {
                    Index = i,
                    Entry = entry,
                    KeepRearSegment =
                        entry.TimingGroup > 0 &&
                        TimingGroupRuntime.VisualTimeMs(
                            entry.TimingGroup,
                            entry.TimeMs) < 0.0,
                });
            }
            var windows = new List<SkyVisualWindowIndex.Window>(Arcs.Count);
            foreach (var info in Arcs)
            {
                var arc = info.Entry;
                info.Start = IndependentVisualClock.VisualTimeMs(arc.TimingGroup, arc.TimeMs);
                info.End = IndependentVisualClock.VisualTimeMs(arc.TimingGroup, arc.TimeMs + DurationOf(arc));
                double min = Math.Min(info.Start, info.End), max = Math.Max(info.Start, info.End);
                windows.Add(new SkyVisualWindowIndex.Window(info.Index, info.Entry.TimingGroup,
                    min, Math.BitIncrement(max)));
            }
            _windows = new SkyVisualWindowIndex(windows);
            _generation = generation;
            _source = source;
            if (_logs++ < 4)
                ChartExtMod.Log.Msg(
                    $"[ChartExt] arc runtime prepared: {Arcs.Count} arc(s)");
            return Arcs.Count > 0;
        }

        private static bool TryResolveMotion(
            ArcInfo info,
            in VisualTrackFrame frame,
            double now,
            out ContinuousVisualMotion motion,
            out bool visible)
        {
            motion = default;
            visible = false;
            ChartExtState.ArcEntry entry = info.Entry;
            int durationMs = DurationOf(entry);
            if (!ContinuousVisualTiming.TryResolveAt(now, entry.TimeMs, entry.TimeMs + durationMs,
                    Clocks[entry.TimingGroup], info.Start, info.End, out motion))
                return false;

            double headLead = motion.LeadMs;
            double tailLead = headLead + motion.DurationMs;
            double spanLow = Math.Min(headLead, tailLead);
            double spanHigh = Math.Max(headLead, tailLead);
            double behindLimit = entry.NoClip
                ? frame.NoClipTailMs
                : frame.MaxLeadMs;
            if (spanHigh < -behindLimit || spanLow > frame.MaxLeadMs)
                return true;
            if (!entry.NoClip &&
                motion.AuthoredProgress >= 1.0)
                return true;
            visible = true;
            return true;
        }

        private static void Update(
            Visual visual,
            ChartExtState.ArcEntry entry,
            bool keepRearSegment,
            in VisualTrackFrame frame,
            double now,
            in ContinuousVisualMotion motion)
        {
            if (visual.GameObject == null ||
                visual.GameObject.Pointer == IntPtr.Zero)
                return;
            float homeY = ReadY(
                frame.Track,
                NativeLayoutCatalog.Track.HomePosition);
            if (!TryGetRenderPath(
                    motion,
                    motion.AuthoredProgress,
                    keepRearSegment || entry.NoClip,
                    out double pathStart,
                    out double pathEnd,
                    out double rootLead,
                    out double zLength))
                return;
            double lineScale = frame.Scale;
            float headDepth = (float)(lineScale * rootLead);
            bool angled = GroupPointFlight.TryGetAxis(entry.TimingGroup, out Vector3 axis);
            Vector3 shadowAxis = new Vector3(axis.x, 0f, axis.z);
            Vector3 root = new Vector3(
                frame.RestPosition.x,
                homeY,
                frame.RestPosition.z + headDepth);
            float meshZScale = (float)(lineScale * zLength);
            Transform transform = visual.GameObject.transform;
            transform.localPosition = angled
                ? GroupPointFlight.Apply(root, frame.RestPosition.z, headDepth, axis) : root;
            transform.localRotation = Quaternion.identity;
            transform.localScale = new Vector3(1f, 1f, meshZScale);
            Transform shadowTransform =
                visual.ShadowGameObject != null
                    ? visual.ShadowGameObject.transform
                    : null;
            if (shadowTransform != null)
            {
                shadowTransform.localPosition = angled
                    ? GroupPointFlight.Apply(root, frame.RestPosition.z, headDepth, shadowAxis) : root;
                shadowTransform.localRotation =
                    Quaternion.identity;
                shadowTransform.localScale =
                    new Vector3(1f, 1f, meshZScale);
            }
            if (!visual.GameObject.activeSelf)
                visual.GameObject.SetActive(true);
            if (visual.ShadowGameObject != null &&
                !visual.ShadowGameObject.activeSelf)
                visual.ShadowGameObject.SetActive(true);
            if (Math.Abs(pathStart - visual.PathStart) > 1e-7 ||
                Math.Abs(pathEnd - visual.PathEnd) > 1e-7 ||
                !visual.FlightAxis.Equals(axis) ||
                !float.IsFinite(visual.ZScale) ||
                Math.Abs(meshZScale - visual.ZScale) > 1e-4f)
            {
                FillMesh(
                    visual, entry, frame,
                    (float)pathStart, (float)pathEnd,
                    meshZScale, false, angled ? axis : null);
                if (visual.ShadowMesh != null)
                {
                    FillMesh(
                        visual, entry, frame,
                        (float)pathStart, (float)pathEnd,
                        meshZScale, true, angled ? shadowAxis : null);
                }
                visual.FlightAxis = axis;
            }
            Bounds visibleBounds = visual.Renderer.bounds;
            if (visual.ShadowRenderer != null)
                visibleBounds.Encapsulate(
                    visual.ShadowRenderer.bounds);
            if (!VisualSpawnTiming.IsBoundsVisible(
                    visibleBounds))
            {
                visual.GameObject.SetActive(false);
                if (visual.ShadowGameObject != null)
                    visual.ShadowGameObject.SetActive(false);
                return;
            }

            ApplyNativeColor(
                visual, frame.TypedTrack,
                entry.GroupId, entry.TimingGroup, now);
        }

        private static bool TryGetRenderPath(
            in ContinuousVisualMotion motion,
            double authoredProgress,
            bool keepWhole,
            out double pathStart,
            out double pathEnd,
            out double rootLead,
            out double zLength)
        {
            pathStart = 0.0;
            pathEnd = 1.0;
            rootLead = motion.LeadMs;
            zLength = motion.DurationMs;
            if (!motion.HasVisualSpan)
            {
                zLength = 0.0;
                return true;
            }
            double head = motion.LeadMs;
            double tail = head + motion.DurationMs;
            if (keepWhole)
            {
                if (motion.DurationMs < 0.0)
                {
                    pathStart = 1.0;
                    pathEnd = 0.0;
                    rootLead = tail;
                    zLength = head - tail;
                }
                return true;
            }
            if (motion.DurationMs > 0.0)
            {
                if (tail < 0.0)
                    return false;
                if (head < 0.0)
                {
                    pathStart = Math.Clamp(
                        authoredProgress, 0.0, 1.0);
                    rootLead = 0.0;
                    zLength = tail;
                }
                return true;
            }
            if (head < 0.0)
                return false;
            if (tail >= 0.0)
            {
                pathStart = 1.0;
                pathEnd = 0.0;
                rootLead = tail;
                zLength = head - tail;
                return true;
            }
            pathStart = Math.Clamp(
                authoredProgress, 0.0, 1.0);
            pathEnd = 0.0;
            rootLead = 0.0;
            zLength = head;
            return true;
        }

        private static void BuildMesh(Visual visual)
        {
            const int sampleCount = Samples;
            const int faceVertexCount = CrossSides * 2;
            int vertexCount =
                sampleCount * faceVertexCount +
                CrossSides * 2;
            int triangleCount =
                (sampleCount - 1) * CrossSides * 6 +
                CrossSides * 3;
            var triangles = new int[triangleCount];
            int triangle = 0;
            for (int i = 0; i < sampleCount - 1; i++)
            {
                for (int c = 0; c < CrossSides; c++)
                {
                    int current =
                        i * faceVertexCount + c * 2;
                    int next = current + faceVertexCount;
                    int a = current;
                    int b = current + 1;
                    int d = next;
                    int e = next + 1;
                    triangles[triangle++] = a;
                    triangles[triangle++] = d;
                    triangles[triangle++] = b;
                    triangles[triangle++] = b;
                    triangles[triangle++] = d;
                    triangles[triangle++] = e;
                }
            }
            int startCap = sampleCount * faceVertexCount;
            int endCap = startCap + CrossSides;
            triangles[triangle++] = startCap;
            triangles[triangle++] = startCap + 1;
            triangles[triangle++] = startCap + 2;
            triangles[triangle++] = startCap;
            triangles[triangle++] = startCap + 2;
            triangles[triangle++] = startCap + 3;
            triangles[triangle++] = endCap;
            triangles[triangle++] = endCap + 2;
            triangles[triangle++] = endCap + 1;
            triangles[triangle++] = endCap;
            triangles[triangle++] = endCap + 3;
            triangles[triangle++] = endCap + 2;

            visual.SampleCount = sampleCount;
            visual.Vertices = new Il2CppInterop.Runtime
                .InteropTypes.Arrays.Il2CppStructArray<Vector3>(
                    vertexCount);
            visual.Colors = new Il2CppInterop.Runtime
                .InteropTypes.Arrays.Il2CppStructArray<Color>(
                    vertexCount);
            visual.Uvs = new Il2CppInterop.Runtime
                .InteropTypes.Arrays.Il2CppStructArray<Vector2>(
                    vertexCount);
            visual.ShadowVertices = new Il2CppInterop.Runtime
                .InteropTypes.Arrays.Il2CppStructArray<Vector3>(
                    vertexCount);
            visual.ShadowColors = new Il2CppInterop.Runtime
                .InteropTypes.Arrays.Il2CppStructArray<Color>(
                    vertexCount);
            visual.ShadowUvs = new Il2CppInterop.Runtime
                .InteropTypes.Arrays.Il2CppStructArray<Vector2>(
                    vertexCount);
            visual.Centers = new Vector3[sampleCount];
            visual.ShadowCenters = new Vector3[sampleCount];
            visual.Triangles = new Il2CppInterop.Runtime
                .InteropTypes.Arrays.Il2CppStructArray<int>(
                    triangles);
            for (int i = 0; i < vertexCount; i++)
            {
                visual.Uvs[i] = new Vector2(0.5f, 0.5f);
                visual.ShadowUvs[i] = new Vector2(0.5f, 0.5f);
            }

            Mesh mesh = visual.Mesh;
            if (mesh == null || mesh.Pointer == IntPtr.Zero)
            {
                mesh = new Mesh { name = "IFCE_ArcPrism" };
                visual.Mesh = mesh;
                visual.Filter.sharedMesh = mesh;
            }
            mesh.Clear();
            mesh.MarkDynamic();
            if (visual.ShadowFilter != null)
            {
                if (visual.ShadowMesh == null ||
                    visual.ShadowMesh.Pointer == IntPtr.Zero)
                {
                    visual.ShadowMesh = new Mesh
                    {
                        name = "IFCE_ArcPrismShadow",
                    };
                    visual.ShadowFilter.sharedMesh =
                        visual.ShadowMesh;
                }
                visual.ShadowMesh.Clear();
                visual.ShadowMesh.MarkDynamic();
            }
            visual.PathStart = double.NaN;
            visual.PathEnd = double.NaN;
            visual.ZScale = float.NaN;
            visual.ShadowPathStart = double.NaN;
            visual.ShadowPathEnd = double.NaN;
            visual.ShadowZScale = float.NaN;
        }

        private static void FillMesh(
            Visual visual,
            ChartExtState.ArcEntry entry,
            in VisualTrackFrame frame,
            float pathStart,
            float pathEnd,
            float zScale,
            bool shadow, Vector3? flightAxis)
        {
            var vertices = shadow
                ? visual.ShadowVertices
                : visual.Vertices;
            var colors = shadow
                ? visual.ShadowColors
                : visual.Colors;
            var uvs = shadow
                ? visual.ShadowUvs
                : visual.Uvs;
            if (vertices == null || colors == null || uvs == null)
                return;
            int sampleCount = visual.SampleCount;
            float trackWidth = frame.TrackWidth;
            float homeY = ReadY(
                frame.Track,
                NativeLayoutCatalog.Track.HomePosition);
            float restY = ReadY(
                frame.Track,
                NativeLayoutCatalog.Track.RestPosition);
            float ySpan = restY - homeY;
            if (!float.IsFinite(ySpan))
                ySpan = 0f;
            float width = Math.Max(
                1e-6f, WidthFraction * trackWidth);
            float halfWidth = width * 0.5f;

            Vector3[] centers = shadow
                ? visual.ShadowCenters
                : visual.Centers;
            for (int i = 0; i < sampleCount; i++)
            {
                float u = sampleCount == 1
                    ? 0f
                    : (float)i / (sampleCount - 1);
                float t = pathStart + (pathEnd - pathStart) * u;
                EasePair(entry.Ease, t, out float xK, out float yK);
                float x = (entry.StartX +
                           (entry.EndX - entry.StartX) * xK - 0.5f) *
                          trackWidth;
                float yValue = entry.StartY +
                               (entry.EndY - entry.StartY) * yK;
                float y = shadow
                    ? 0f
                    : (yValue - GroundY) /
                      (SkyY - GroundY) * ySpan;
                if (flightAxis.HasValue && u != 0f)
                {
                    Vector3 axis = flightAxis.Value;
                    float depth = u * zScale;
                    centers[i] = new Vector3(x + depth * axis.x, y + depth * axis.y, u * axis.z);
                }
                else
                    centers[i] = new Vector3(x, y, u);
            }

            int vertex = 0;
            Vector2[] crossSection =
            {
                new Vector2(halfWidth, halfWidth),
                new Vector2(halfWidth, -halfWidth),
                new Vector2(-halfWidth, -halfWidth),
                new Vector2(-halfWidth, halfWidth),
            };
            float[] shade =
            {
                1.00f, 0.72f, 0.62f, 0.78f,
            };
            for (int i = 0; i < sampleCount; i++)
            {
                Vector3 center = centers[i];
                int baseVertex = i * CrossSides * 2;
                for (int c = 0; c < CrossSides; c++)
                {
                    Vector2 a = crossSection[c];
                    Vector2 b = crossSection[
                        (c + 1) % CrossSides];
                    vertices[vertex++] = center +
                        new Vector3(a.x, a.y, 0f);
                    vertices[vertex++] = center +
                        new Vector3(b.x, b.y, 0f);
                    float value = shade[c];
                    colors[baseVertex + c * 2] =
                        new Color(value, value, value, 1f);
                    colors[baseVertex + c * 2 + 1] =
                        new Color(value, value, value, 1f);
                }
            }
            int startCap = sampleCount * CrossSides * 2;
            for (int c = 0; c < CrossSides; c++)
            {
                Vector2 p = crossSection[c];
                vertices[vertex++] = centers[0] +
                    new Vector3(p.x, p.y, 0f);
                colors[startCap + c] =
                    new Color(0.68f, 0.68f, 0.68f, 1f);
            }
            int endCap = startCap + CrossSides;
            Vector3 endCenter = centers[sampleCount - 1];
            for (int c = 0; c < CrossSides; c++)
            {
                Vector2 p = crossSection[c];
                vertices[vertex++] = endCenter +
                    new Vector3(p.x, p.y, 0f);
                colors[endCap + c] =
                    new Color(0.68f, 0.68f, 0.68f, 1f);
            }
            Mesh mesh = shadow ? visual.ShadowMesh : visual.Mesh;
            if (mesh != null && mesh.Pointer != IntPtr.Zero)
            {
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.uv = uvs;
                mesh.triangles = visual.Triangles;
                mesh.RecalculateBounds();
            }
            if (shadow)
            {
                visual.ShadowPathStart = pathStart;
                visual.ShadowPathEnd = pathEnd;
                visual.ShadowZScale = zScale;
            }
            else
            {
                visual.PathStart = pathStart;
                visual.PathEnd = pathEnd;
                visual.ZScale = zScale;
            }
        }

        private static Vector3 TangentAt(
            Vector3[] centers,
            int index,
            float trackWidth,
            float zScale)
        {
            int a = index > 0 ? index - 1 : index;
            int b = index + 1 < centers.Length ? index + 1 : index;
            if (a == b)
                return new Vector3(0f, 0f, 1f);
            Vector3 tangent = centers[b] - centers[a];
            tangent.z *= zScale;
            return tangent;
        }

        private static void CrossSection(
            Vector3 tangent,
            ref Vector3 previousSide,
            out Vector3 side,
            out Vector3 normal)
        {
            Vector3 planar = new Vector3(
                tangent.x, 0f, tangent.z);
            if (planar.sqrMagnitude > LengthEpsilon)
                side = Vector3.Cross(
                    Vector3.up, planar).normalized;
            else
                side = previousSide;
            normal = Vector3.Cross(tangent, side);
            if (normal.sqrMagnitude > LengthEpsilon)
                normal.Normalize();
            else
                normal = Vector3.up;
            previousSide = side;
        }

        private static void EasePair(
            int ease, float t, out float x, out float y)
        {
            t = Mathf.Clamp01(t);
            float fast =
                (float)Math.Sin(t * Math.PI * 0.5);
            float slow =
                (float)(1.0 - Math.Cos(t * Math.PI * 0.5));
            switch (ease)
            {
                case 1: x = fast; y = t; return;
                case 2: x = slow; y = t; return;
                case 3: x = fast; y = fast; return;
                case 4: x = fast; y = slow; return;
                case 5: x = slow; y = fast; return;
                case 6: x = slow; y = slow; return;
                case EaseB:
                    if (t <= 0.5f)
                    {
                        x = y = (float)(
                            (1.0 - Math.Cos(t * Math.PI)) * 0.5);
                        return;
                    }
                    x = y = (float)(
                        0.5 + Math.Sin(
                            (t * 2.0 - 1.0) *
                            Math.PI * 0.5) * 0.5);
                    return;
                default: x = y = t; return;
            }
        }

        private static float SmoothStep(
            float a, float b, float x)
        {
            if (Math.Abs(b - a) < 1e-9f)
                return x >= b ? 1f : 0f;
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static float ReadY(IntPtr track, int offset)
        {
            return BitConverter.Int32BitsToSingle(
                Marshal.ReadInt32(track + offset + 4));
        }

        private static void ApplyNativeColor(
            Visual visual,
            Il2Cppifapp.Game.Scenes.Game.Track track,
            long authoredGroup, int timingGroup,
            double nowMs)
        {
            try
            {
                var details = track.safeAreaColorDetails;
                bool colored = SkyColorRuntime.TryGetActiveColor(authoredGroup, nowMs, out var style);
                if (colored && track.safeAreaColorDetails != null)
                {
                    var tinted = SkyColorRuntime.GetClone(
                        track.safeAreaColorDetails.Pointer,
                        style);
                    if (tinted != null)
                        details = tinted;
                }
                if (visual.BandArea != null)
                    visual.BandArea.colorDetails = details;
                if (visual.ShadowArea != null)
                    visual.ShadowArea.colorDetails = details;
                uint lineRgba = DefaultArcRgba;
                if (colored)
                    lineRgba = style.HasAlpha ? style.Rgba : (style.Rgba & 0xFFFFFF00u) | (lineRgba & 0xFFu);
                float alpha = visual.SupportsGroupAlpha
                    ? ChartExtState.GroupAlphaAt(timingGroup, nowMs)
                    : 1f;
                ApplyShadowAlpha(visual, alpha);
                LineVisualRuntime.ApplyRendererColor(visual.Renderer, lineRgba, alpha);
            }
            catch { }
        }

        private static void ApplyShadowAlpha(Visual visual, float alpha)
        {
            if (visual.LastShadowAlpha == alpha ||
                visual.ShadowMaterial == null || visual.ShadowRenderer == null)
                return;
            if (alpha == 1f)
            {
                visual.ShadowRenderer.SetPropertyBlock(null);
                visual.LastShadowAlpha = 1f;
                return;
            }
            visual.ShadowAlphaBlock ??= new MaterialPropertyBlock();
            Color color = visual.ShadowMaterial.GetColor(ShadowColorId);
            color.a *= alpha;
            visual.ShadowAlphaBlock.SetColor(ShadowColorId, color);
            visual.ShadowRenderer.SetPropertyBlock(visual.ShadowAlphaBlock);
            visual.LastShadowAlpha = alpha;
        }

        private static Visual Acquire(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            Visual visual = Pool.Count > 0
                ? Pool.Pop()
                : CreateVisual(track);
            if (visual == null)
                return null;
            visual.GameObject.SetActive(true);
            return visual;
        }

        private static Visual CreateVisual(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            GameObject bodyObject = null;
            GameObject shadowObject = null;
            var ownedMaterials = new List<Material>(2);
            try
            {
                if (track == null ||
                    track.safeAreaPrefab == null ||
                    track.safeAreaPrefab.Pointer == IntPtr.Zero)
                    return null;
                bodyObject = UnityEngine.Object.Instantiate(
                    track.safeAreaPrefab);
                bodyObject.name = "IFCE_ArcSkyArea";
                shadowObject = track.safeAreaShadowPrefab != null &&
                    track.safeAreaShadowPrefab.Pointer != IntPtr.Zero
                    ? UnityEngine.Object.Instantiate(
                        track.safeAreaShadowPrefab)
                    : null;
                if (shadowObject != null)
                    shadowObject.name = "IFCE_ArcSkyAreaShadow";
                Transform parent = track.notesContainer;
                if (parent == null || parent.Pointer == IntPtr.Zero)
                    parent = track.transform;
                if (parent != null && parent.Pointer != IntPtr.Zero)
                {
                    bodyObject.transform.SetParent(parent, false);
                    if (shadowObject != null)
                        shadowObject.transform.SetParent(parent, false);
                }

                var filter = bodyObject.GetComponent<MeshFilter>();
                var renderer = bodyObject.GetComponent<MeshRenderer>();
                if (filter == null || renderer == null)
                    throw new InvalidOperationException(
                        "safeAreaPrefab is missing MeshFilter/MeshRenderer");
                var bodyArea = bodyObject.GetComponent<
                    Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
                if (bodyArea != null)
                {
                    bodyArea.meshFilter = filter;
                    bodyArea.meshRenderer = renderer;
                }
                if (renderer.sharedMaterial != null)
                {
                    Material lineMaterial =
                        LineVisualRuntime.GetSharedMaterial();
                    if (lineMaterial != null &&
                        lineMaterial.Pointer != IntPtr.Zero)
                    {
                        renderer.sharedMaterial = lineMaterial;
                    }
                    else
                    {
                        var material = new Material(
                            renderer.sharedMaterial)
                        {
                            name = "IFCE_ArcSkyAreaMaterial",
                        };
                        renderer.sharedMaterial = material;
                        ownedMaterials.Add(material);
                    }
                }

                MeshFilter shadowFilter = null;
                MeshRenderer shadowRenderer = null;
                Material ownedShadowMaterial = null;
                Il2Cppifapp.Game.Scenes.Game.SkySafeArea shadowArea = null;
                if (shadowObject != null)
                {
                    shadowFilter =
                        shadowObject.GetComponent<MeshFilter>();
                    shadowRenderer =
                        shadowObject.GetComponent<MeshRenderer>();
                    shadowArea = shadowObject.GetComponent<
                        Il2Cppifapp.Game.Scenes.Game.SkySafeArea>();
                    if (shadowArea != null)
                    {
                        shadowArea.meshFilter = shadowFilter;
                        shadowArea.meshRenderer = shadowRenderer;
                    }
                    if (shadowRenderer != null &&
                        shadowRenderer.sharedMaterial != null)
                    {
                        var material = new Material(
                            shadowRenderer.sharedMaterial)
                        {
                            name = "IFCE_ArcSkyAreaShadowMaterial",
                        };
                        shadowRenderer.sharedMaterial = material;
                        ownedMaterials.Add(material);
                        ownedShadowMaterial = material;
                    }
                }

                var mesh = new Mesh { name = "IFCE_ArcPrism" };
                filter.sharedMesh = mesh;
                if (shadowFilter != null)
                    shadowFilter.sharedMesh = mesh;
                bodyObject.SetActive(false);
                if (shadowObject != null)
                    shadowObject.SetActive(false);
                var visual = new Visual
                {
                    GameObject = bodyObject,
                    Filter = filter,
                    Renderer = renderer,
                    ShadowGameObject = shadowObject,
                    ShadowFilter = shadowFilter,
                    ShadowRenderer = shadowRenderer,
                    ShadowMaterial = ownedShadowMaterial,
                    SupportsGroupAlpha =
                        LineVisualRuntime.SupportsSharedMaterialGroupAlpha(renderer.sharedMaterial) &&
                        (shadowObject == null || ownedShadowMaterial != null &&
                         ownedShadowMaterial.shader != null &&
                         ownedShadowMaterial.shader.name == "Unlit/StenciledUnlitSprite" &&
                         ownedShadowMaterial.passCount == 1 &&
                         ownedShadowMaterial.HasProperty(ShadowColorId) &&
                         TrackFadeShaderPolicy.TryAdmit(ownedShadowMaterial, out _, out _)),
                    BandArea = bodyArea,
                    ShadowArea = shadowArea,
                    Mesh = mesh,
                };
                visual.OwnedMaterials.AddRange(ownedMaterials);
                return visual;
            }
            catch (Exception e)
            {
                for (int i = 0; i < ownedMaterials.Count; i++)
                    TryDestroy(ownedMaterials[i]);
                TryDestroy(bodyObject);
                TryDestroy(shadowObject);
                if (_errors++ < 10)
                    ChartExtMod.Log.Error(
                        "[ChartExt] arc object create failed: " +
                        e.Message);
                return null;
            }
        }

        private static void Release(Visual visual)
        {
            if (visual == null) return;
            try
            {
                if (visual.GameObject != null &&
                    visual.GameObject.Pointer != IntPtr.Zero)
                    visual.GameObject.SetActive(false);
                if (visual.ShadowGameObject != null &&
                    visual.ShadowGameObject.Pointer != IntPtr.Zero)
                    visual.ShadowGameObject.SetActive(false);
            }
            catch { }
            Pool.Push(visual);
        }

        private static void ReleaseAll()
        {
            foreach (KeyValuePair<int, Visual> pair in Assigned)
                Release(pair.Value);
            Assigned.Clear();
        }

        private static void DestroyVisual(Visual visual)
        {
            if (visual == null) return;
            for (int i = 0; i < visual.OwnedMaterials.Count; i++)
                TryDestroy(visual.OwnedMaterials[i]);
            visual.OwnedMaterials.Clear();
            try
            {
                if (visual.Mesh != null &&
                    visual.Mesh.Pointer != IntPtr.Zero)
                    UnityEngine.Object.Destroy(visual.Mesh);
            }
            catch { }
            try
            {
                if (visual.GameObject != null &&
                    visual.GameObject.Pointer != IntPtr.Zero)
                    UnityEngine.Object.Destroy(visual.GameObject);
            }
            catch { }
            try
            {
                if (visual.ShadowGameObject != null &&
                    visual.ShadowGameObject.Pointer != IntPtr.Zero)
                    UnityEngine.Object.Destroy(
                        visual.ShadowGameObject);
            }
            catch { }
        }

        private static void TryDestroy(
            UnityEngine.Object value)
        {
            try
            {
                if (value != null &&
                    value.Pointer != IntPtr.Zero)
                    UnityEngine.Object.Destroy(value);
            }
            catch { }
        }
    }
}
