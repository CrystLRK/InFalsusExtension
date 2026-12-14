using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// Independent visual runtime for the decorative line() statement.
    /// A line never enters the native note/judge/record pools. The runtime owns
    /// its pooled GameObjects, ribbon meshes and shared material; it does not
    /// call SkySafeArea._KZ or touch the authored SkyArea pipeline.
    /// </summary>
    internal static class LineVisualRuntime
    {
        private const float LineWidthFraction = 0.01f;
        private const float LengthEpsilon = 1e-6f;
        private const float GroundY = -0.2f;
        private const float SkyY = 1f;
        private const int EaseB = 7;

        private sealed class LineInfo
        {
            public int Index;
            public ChartExtState.LineEntry Entry;
            public bool KeepRearSegment;
            public ContinuousVisualPath Path;
        }

        private sealed class Visual
        {
            public GameObject GameObject;
            public int OwnerTrackId, OwnerParentId, Generation;
            public MeshFilter Filter;
            public MeshRenderer Renderer;
            public Mesh Mesh;
            public MaterialPropertyBlock Block;
            public Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<Vector3> Vertices;
            public Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<Color> Colors;
            public Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<Vector2> Uvs;
            public Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<int> Triangles;
            public Vector3[] Centers;
            public int SampleCount;
            public bool LayoutUploaded;
            public ContinuousVisualPath Geometry;
            public double IntegratedScale = double.NaN;
            public double PathStart = double.NaN;
            public double PathEnd = double.NaN;
            public float ZScale = float.NaN;
            public bool Planar;
            public Vector3 FlightAxis;
            public uint LastRgba;
            public float LastGroupAlpha;
            public bool HasLastRgba;
        }

        private static SkyVisualWindowIndex _windows, _practiceWindows;
        private static PlaybackRange? _indexedRange;

        private static SkyVisualWindowIndex SelectWindows(PlaybackRange? selection)
        {
            if (selection is not { } range) return _windows;
            if (_practiceWindows != null && _indexedRange == range) return _practiceWindows;

            // Both indices address the same authored line and the same pooled actor.
            var windows = new List<SkyVisualWindowIndex.Window>();
            foreach (var info in Lines)
            {
                var entry = info.Entry;
                if (range.IncludesWhole(entry.TimeMs, (double)entry.TimeMs + entry.DurationMs))
                    windows.Add(new SkyVisualWindowIndex.Window(info.Index, entry.TimingGroup,
                        info.Path.Minimum, Math.BitIncrement(info.Path.Maximum)));
            }
            var index = new SkyVisualWindowIndex(windows);
            _indexedRange = range;
            _practiceWindows = index;
            ChartExtMod.Log.Msg($"[Practice] lines kept={windows.Count} total={Lines.Count} A={range.StartMs:F1} B={range.EndMs:F1}");
            return index;
        }

        private static void ResetWindows()
        {
            _windows = _practiceWindows = null;
            _indexedRange = null;
            Candidates.Clear();
            Clocks.Clear();
        }
        private static readonly List<int> Candidates = new List<int>();
        private static readonly Dictionary<int, double> Clocks = new Dictionary<int, double>();
        private static readonly List<LineInfo> Lines =
            new List<LineInfo>();
        private static readonly Dictionary<int, Visual> Assigned =
            new Dictionary<int, Visual>();
        private static readonly HashSet<int> Seen =
            new HashSet<int>();
        private static readonly List<int> Dead = new List<int>();
        // One shared free list. Prefer a mesh with the same row count without
        // reserving a separate high-water mark for each layout.
        private static readonly List<Visual> Pool = new List<Visual>();
        private static Visual TakeFree(int rows)
        {
            int last = Pool.Count - 1, index = last;
            if (rows > 0)
                for (int i = last; i >= 0 && i > last - 16; --i)
                    if (Pool[i].SampleCount == rows) { index = i; break; }
            Visual visual = Pool[index];
            Pool[index] = Pool[last];
            Pool.RemoveAt(last);
            return visual;
        }
        private static Material _material;
        private static Texture2D _edgeTexture;
        private static MaterialPropertyBlock _sharedColorBlock;
        private static int _colorId;
        private static int _baseColorId;
        private static bool _propertyIdsReady;
        private static bool _supportsGroupAlpha;
        private static bool _resourcesReady;
        private static int _generation = -1;
        private static int _retiredGeneration = -1, _ownerTrackId, _ownerParentId;
        private static IntPtr _ownerTrackPointer, _ownerParentPointer;
        private static Transform _ownerParent;
        private static ChartRuntimeFrame _ownerFrame;
        private static int _initialClockGeneration = -1;
        private static double _initialGlobalSpeed = 1.0;
        private static int _errors;
        private static int _logs;

        internal static void Tick(
            Il2Cppifapp.Game.Scenes.Game.Track track, PlaybackRange? selection)
        {
            if (!BuildProfile.Supports(NativeCapability.VisualNotes))
                return;
            try
            {
                if (track == null || track.Pointer == IntPtr.Zero)
                    return;
                if (TimingGroupRuntime.IsResumeTransition())
                    return;
                if (!EnsureChart(track))
                    return;
                if (!EnsureResources())
                    return;

                if (!VisualTrackFrame.TryCapture(track, out VisualTrackFrame frame))
                    return;
                double now = frame.NowMs;
                if (!double.IsFinite(now))
                    return;

                Seen.Clear();
                Candidates.Clear();
                Clocks.Clear();
                double rear = Math.Max(frame.NoClipTailMs, frame.MaxLeadMs);
                var windows = SelectWindows(selection);
                for (int clock = 0; clock < windows.ClockCount; clock++)
                {
                    int group = windows.ClockAt(clock);
                    double position = group == 0 && now < 0.0
                        ? now * _initialGlobalSpeed
                        : IndependentVisualClock.VisualTimeMs(group, now);
                    Clocks.Add(group, position);
                    // The index is half-open. The exact per-object check below is inclusive.
                    windows.Query(clock, position, frame.MaxLeadMs + 0.001, rear + 0.001, Candidates);
                }
                Candidates.Sort();
                foreach (int i in Candidates)
                {
                    LineInfo info = Lines[i];
                    if (!TryResolveMotion(
                            info, frame, now,
                            out ContinuousVisualMotion motion,
                            out bool visible))
                    {
                        continue;
                    }
                    if (!visible)
                        continue;
                    if (!info.Entry.NoClip &&
                        SceneControlRuntime.IsTimingGroupHidden(
                            info.Entry.TimingGroup))
                        continue;
                    bool assigned = Assigned.TryGetValue(info.Index, out Visual visual);
                    if (assigned && !Reusable(visual))
                    {
                        Assigned.Remove(info.Index); DestroyVisual(visual); assigned = false;
                    }
                    if (!assigned)
                    {
                        visual = Acquire(frame.TypedTrack, Math.Max(2, info.Path.Count));
                        if (visual == null) continue;
                        try
                        {
                            BuildMesh(visual, info.Entry, info.Path, frame);
                        }
                        catch
                        {
                            DestroyVisual(visual);
                            throw;
                        }
                        Assigned[info.Index] = visual;
                    }
                    Seen.Add(info.Index);
                    Update(
                        visual, info.Entry, info.KeepRearSegment,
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
                        "[ChartExt] line visual tick failed: " + e);
            }
        }

        internal static void ResetForChartSwitch()
        {
            if (_material == null) _resourcesReady = false;
            ReleaseAll();
            ResetWindows();
            Lines.Clear();
            Seen.Clear();
            Dead.Clear();
            while (Pool.Count > 0)
            {
                Visual visual = TakeFree(0);
                DestroyVisual(visual);
            }
            _generation = -1;
            _retiredGeneration = -1;
            _ownerTrackId = _ownerParentId = 0;
            _ownerTrackPointer = _ownerParentPointer = IntPtr.Zero;
            _ownerParent = null; _ownerFrame = null;
            _initialClockGeneration = -1;
            _initialGlobalSpeed = 1.0;
        }

        // Complete native _ab initial-speed scan (current RVA 536540).
        // Event order is the final payload order; do not extend a future step.
        internal static double ReadInitialGlobalSpeed(byte[] nativeEvents)
        {
            if (nativeEvents == null || nativeEvents.Length % 32 != 0)
                throw new ArgumentException("Invalid line clock event payload");
            double speed = 1.0;
            for (int offset = 0; offset < nativeEvents.Length; offset += 32)
            {
                if (BitConverter.ToUInt32(nativeEvents, offset + 8) > 0.01)
                    break;
                if (BitConverter.ToUInt32(nativeEvents, offset + 12) == 0)
                    speed = BitConverter.ToDouble(nativeEvents, offset + 16);
            }
            return ValidateInitialSpeed(speed);
        }

        internal static double ReadInitialGlobalSpeed(
            IReadOnlyList<Icp1Codec.Event> events)
        {
            if (events == null)
                throw new ArgumentNullException(nameof(events));
            double speed = 1.0;
            for (int i = 0; i < events.Count; i++)
            {
                Icp1Codec.Event item = events[i];
                if (item.TimeMs > 0.01) break;
                if (item.Type == 0)
                    speed = BitConverter.Int64BitsToDouble((long)item.Value1);
            }
            return ValidateInitialSpeed(speed);
        }

        internal static void ConfigureInitialGlobalSpeed(
            int generation, double speed)
        {
            _initialGlobalSpeed = ValidateInitialSpeed(speed);
            _initialClockGeneration = generation;
        }

        private static double ValidateInitialSpeed(double speed)
        {
            if (!double.IsFinite(speed))
                throw new ArgumentException("Non-finite line initial speed");
            return speed;
        }

        private static void EnsureInitialGlobalSpeed(int generation)
        {
            if (_initialClockGeneration == generation) return;
            // Compatibility for callers without a prepared native payload.
            double speed = 1.0;
            for (int i = 0; i < ChartExtState.SpeedEvents.Count; i++)
            {
                ChartExtState.SpeedEvent item = ChartExtState.SpeedEvents[i];
                if (item.TimeMs > 0.01) break;
                speed = item.Mult;
            }
            ConfigureInitialGlobalSpeed(generation, speed);
        }

        private static bool EnsureChart(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            int generation = ChartExtState.ChartGeneration;
            ChartRuntimeFrame runtime = ChartRuntimeContext.Current;
            Transform parent = track.notesContainer;
            if (parent == null) parent = track.transform;
            int trackId = track.GetInstanceID();
            int parentId = parent == null ? 0 : parent.GetInstanceID();
            bool sameOwner = _ownerTrackId == trackId && _ownerTrackPointer == track.Pointer &&
                _ownerParentId == parentId && parent != null && _ownerParent != null &&
                _ownerParentPointer == parent.Pointer && ReferenceEquals(_ownerFrame, runtime);
            if (_ownerTrackId != 0 && (!sameOwner || _generation != generation))
            {
                int previousGeneration = _generation;
                RetireOwner();
                _retiredGeneration = previousGeneration;
            }
            if (runtime == null || runtime.Generation != generation || !runtime.IsExtension ||
                ChartExtState.LineEntries.Count == 0 || parent == null ||
                _retiredGeneration == generation) return false;
            if (sameOwner && _generation == generation) return Lines.Count > 0;
            _ownerTrackId = trackId; _ownerTrackPointer = track.Pointer;
            _ownerParentId = parentId; _ownerParentPointer = parent.Pointer;
            _ownerParent = parent; _ownerFrame = runtime;
            ResetWindows();
            Lines.Clear();
            EnsureInitialGlobalSpeed(generation);
            for (int i = 0; i < ChartExtState.LineEntries.Count; i++)
            {
                ChartExtState.LineEntry entry =
                    ChartExtState.LineEntries[i];
                Lines.Add(new LineInfo
                {
                    Index = i,
                    Entry = entry,
                    Path = ContinuousVisualPath.ForGroup(entry.TimingGroup, entry.TimeMs,
                        (double)entry.TimeMs + entry.DurationMs),
                    // Negative history is valid for global and named clocks.
                    KeepRearSegment =
                        TimingGroupRuntime.VisualTimeMs(
                            entry.TimingGroup,
                            entry.TimeMs) < 0.0,
                });
            }
            var windows = new List<SkyVisualWindowIndex.Window>(Lines.Count);
            foreach (var info in Lines)
            {
                double min = info.Path.Minimum, max = info.Path.Maximum;
                windows.Add(new SkyVisualWindowIndex.Window(info.Index, info.Entry.TimingGroup,
                    min, Math.BitIncrement(max)));
            }
            _windows = new SkyVisualWindowIndex(windows);
            _generation = generation;
            if (_logs++ < 4)
            {
                ChartExtMod.Log.Msg(
                    $"[ChartExt] line runtime prepared: {Lines.Count} line(s)");
            }
            return Lines.Count > 0;
        }

        private static void RetireOwner()
        {
            foreach (Visual visual in Assigned.Values) DestroyVisual(visual);
            Assigned.Clear();
            while (Pool.Count != 0) DestroyVisual(TakeFree(0));
            ResetWindows();
            Lines.Clear(); Seen.Clear(); Dead.Clear();
            _ownerTrackId = _ownerParentId = 0;
            _ownerTrackPointer = _ownerParentPointer = IntPtr.Zero;
            _ownerParent = null; _ownerFrame = null;
            _generation = -1;
        }

        private static bool Reusable(Visual visual)
        {
            try
            {
                if (visual == null || visual.OwnerTrackId != _ownerTrackId ||
                    visual.OwnerParentId != _ownerParentId || visual.Generation != _generation ||
                    visual.GameObject == null || visual.Filter == null || visual.Renderer == null ||
                    visual.Mesh == null || _ownerParent == null) return false;
                Transform parent = visual.GameObject.transform.parent;
                return parent != null && parent.Pointer == _ownerParentPointer &&
                    parent.GetInstanceID() == _ownerParentId;
            }
            catch { return false; }
        }

        private static bool TryResolveMotion(
            LineInfo info,
            in VisualTrackFrame frame,
            double now,
            out ContinuousVisualMotion motion,
            out bool visible)
        {
            motion = default;
            visible = false;
            ChartExtState.LineEntry entry = info.Entry;
            int durationMs = entry.DurationMs;
            if (!ContinuousVisualTiming.TryResolveAt(now, entry.TimeMs, entry.TimeMs + durationMs,
                    Clocks[entry.TimingGroup], info.Path.Wind[0], info.Path.Wind[^1], out motion))
                return false;

            double behindLimit = entry.NoClip ? frame.NoClipTailMs : frame.MaxLeadMs;
            if (!info.Path.Intersects(motion.VisualNowMs, behindLimit, frame.MaxLeadMs))
                return true;
            if (!entry.NoClip && now >= (double)entry.TimeMs + Math.Max(1, durationMs))
                return true;
            visible = true;
            return true;
        }

        private static void Update(
            Visual visual,
            ChartExtState.LineEntry entry,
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
            double pathStart = keepRearSegment || entry.NoClip ? 0.0 : motion.AuthoredProgress;
            double pathEnd = 1.0;
            double rootLead = motion.LeadMs;
            double lineScale = frame.Scale;
            float headDepth = (float)(lineScale * rootLead);
            bool angled = GroupPointFlight.TryGetAxis(entry.TimingGroup, out Vector3 axis);
            Vector3 root = new Vector3(
                frame.RestPosition.x,
                homeY,
                frame.RestPosition.z + headDepth);
            if (angled)
                root = GroupPointFlight.Apply(root, frame.RestPosition.z, headDepth, axis);
            bool planar = entry.DurationMs == 0;
            float meshZScale = 1f;
            Transform transform = visual.GameObject.transform;
            transform.localPosition = root;
            transform.localScale = new Vector3(1f, 1f, meshZScale);
            if (!visual.GameObject.activeSelf)
                visual.GameObject.SetActive(true);
            if (Math.Abs(pathStart - visual.PathStart) > 1e-7 ||
                Math.Abs(pathEnd - visual.PathEnd) > 1e-7 ||
                visual.Planar != planar || visual.IntegratedScale != frame.Scale ||
                !visual.FlightAxis.Equals(axis) ||
                !float.IsFinite(visual.ZScale) ||
                Math.Abs(meshZScale - visual.ZScale) > 1e-4f)
                FillMesh(
                    visual, entry, frame,
                    (float)pathStart, (float)pathEnd,
                    meshZScale,
                    planar, angled, axis);

            uint rgba = 0x9178AA7Du;
            if (SkyColorRuntime.TryGetActiveLineColor(
                    entry.GroupId, now, out uint activeRgba))
                rgba = activeRgba;
            float groupAlpha = _supportsGroupAlpha
                ? ChartExtState.GroupAlphaAt(entry.TimingGroup, now)
                : 1f;
            ApplyColor(visual, rgba, groupAlpha);
        }

        private static void BuildMesh(
            Visual visual,
            ChartExtState.LineEntry entry, ContinuousVisualPath path,
            in VisualTrackFrame frame)
        {
            visual.Geometry = path;
            int sampleCount = Math.Max(2, path.Count);
            visual.PathStart = visual.PathEnd = visual.ZScale = float.NaN;
            visual.Planar = false;
            if (visual.SampleCount == sampleCount && visual.LayoutUploaded &&
                visual.Mesh != null && visual.Mesh.Pointer != IntPtr.Zero)
                return;
            visual.LayoutUploaded = false;
            int vertexCount = sampleCount * 4;
            int triangleCount =
                (sampleCount - 1) * 4 * 6 + 2 * 6;
            var triangles = new int[triangleCount];
            int triangle = 0;
            for (int i = 0; i < sampleCount - 1; i++)
            {
                for (int c = 0; c < 4; c++)
                {
                    int current = i * 4;
                    int next = current + 4;
                    int a = current + c;
                    int b = current + (c + 1) % 4;
                    int d = next + c;
                    int e = next + (c + 1) % 4;
                    triangles[triangle++] = a;
                    triangles[triangle++] = d;
                    triangles[triangle++] = b;
                    triangles[triangle++] = b;
                    triangles[triangle++] = d;
                    triangles[triangle++] = e;
                }
            }
            int startBase = 0;
            triangles[triangle++] = startBase;
            triangles[triangle++] = startBase + 1;
            triangles[triangle++] = startBase + 2;
            triangles[triangle++] = startBase;
            triangles[triangle++] = startBase + 2;
            triangles[triangle++] = startBase + 3;
            int endBase = (sampleCount - 1) * 4;
            triangles[triangle++] = endBase;
            triangles[triangle++] = endBase + 2;
            triangles[triangle++] = endBase + 1;
            triangles[triangle++] = endBase;
            triangles[triangle++] = endBase + 3;
            triangles[triangle++] = endBase + 2;

            if (visual.SampleCount != sampleCount)
            {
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
                visual.Centers = new Vector3[sampleCount];
            }
            for (int i = 0; i < sampleCount; i++)
            {
                int vertex = i * 4;
                for (int c = 0; c < 4; c++)
                {
                    visual.Uvs[vertex + c] = new Vector2(0.5f, 0.5f);
                    visual.Colors[vertex + c] = Color.white;
                }
            }
            if (visual.Triangles == null ||
                visual.Triangles.Length != triangles.Length)
                visual.Triangles = new Il2CppInterop.Runtime
                    .InteropTypes.Arrays.Il2CppStructArray<int>(
                        triangles);
            else
                for (int i = 0; i < triangles.Length; i++)
                    visual.Triangles[i] = triangles[i];

            Mesh mesh = visual.Mesh;
            if (mesh == null || mesh.Pointer == IntPtr.Zero)
            {
                mesh = new Mesh { name = "IFCE_LineRibbon" };
                visual.Mesh = mesh;
                visual.Filter.sharedMesh = mesh;
            }
            mesh.Clear();
            mesh.MarkDynamic();
        }

        private static void FillMesh(
            Visual visual,
            ChartExtState.LineEntry entry,
            in VisualTrackFrame frame,
            float pathStart,
            float pathEnd,
            float zScale,
            bool planar, bool angled, Vector3 axis)
        {
            if (visual.Vertices == null ||
                visual.Colors == null)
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
            if (!float.IsFinite(ySpan)) ySpan = 0f;
            float width = Math.Max(1e-6f,
                LineWidthFraction * trackWidth);
            float halfWidth = width * 0.5f;

            Vector3[] centers = visual.Centers;
            if (centers == null || centers.Length != sampleCount)
            {
                centers = new Vector3[sampleCount];
                visual.Centers = centers;
            }
            for (int i = 0; i < sampleCount; i++)
            {
                double authored = visual.Geometry.Times[Math.Min(i, visual.Geometry.Count - 1)];
                float t = Math.Max(pathStart, (float)visual.Geometry.ProgressAt(authored));
                if (planar) t = (float)i / (sampleCount - 1);
                EasePair(entry.Ease, t, out float xK, out float yK);
                float x = (entry.StartX +
                           (entry.EndX - entry.StartX) * xK - 0.5f) *
                          trackWidth;
                float yValue = entry.StartY +
                               (entry.EndY - entry.StartY) * yK;
                float y = (yValue - GroundY) /
                          (SkyY - GroundY) * ySpan;
                double time = visual.Geometry.StartMs +
                    (visual.Geometry.EndMs - visual.Geometry.StartMs) * t;
                float z = planar ? 0f : (float)(frame.Scale *
                    (visual.Geometry.WindAt(time) - visual.Geometry.Wind[0]));
                centers[i] = new Vector3(x, y, z);
            }

            int vertex = 0;
            Vector3 previousSide = new Vector3(1f, 0f, 0f);
            for (int i = 0; i < sampleCount; i++)
            {
                Vector3 tangent = TangentAt(
                    centers, i, entry, trackWidth, zScale);
                CrossSection(tangent, ref previousSide, out Vector3 side,
                    out Vector3 normal);
                Vector3 center = centers[i];
                Vector3 p0 = center + side * halfWidth;
                Vector3 p1 = center + normal * halfWidth;
                Vector3 p2 = center - side * halfWidth;
                Vector3 p3 = center - normal * halfWidth;
                if (planar)
                {
                    p0.z = 0f;
                    p1.z = 0f;
                    p2.z = 0f;
                    p3.z = 0f;
                }
                if (angled && !planar && center.z != 0f)
                {
                    // All four corners share this authored sample's travel.
                    Vector3 delta = axis * center.z - new Vector3(0f, 0f, center.z);
                    p0 += delta;
                    p1 += delta;
                    p2 += delta;
                    p3 += delta;
                }
                visual.Vertices[vertex++] = p0;
                visual.Vertices[vertex++] = p1;
                visual.Vertices[vertex++] = p2;
                visual.Vertices[vertex++] = p3;
            }
            Mesh mesh = visual.Mesh;
            if (mesh != null && mesh.Pointer != IntPtr.Zero)
            {
                mesh.SetVertices(visual.Vertices);
                if (!visual.LayoutUploaded)
                {
                    mesh.SetColors(visual.Colors);
                    mesh.uv = visual.Uvs;
                    mesh.triangles = visual.Triangles;
                    visual.LayoutUploaded = true;
                }
                mesh.RecalculateBounds();
            }
            visual.IntegratedScale = frame.Scale;
            visual.PathStart = pathStart;
            visual.PathEnd = pathEnd;
            visual.ZScale = zScale;
            visual.Planar = planar;
            visual.FlightAxis = axis;
        }

        private static Vector3 TangentAt(
            Vector3[] centers, int index,
            ChartExtState.LineEntry entry, float trackWidth,
            float zScale)
        {
            int a = index > 0 ? index - 1 : index;
            int b = index + 1 < centers.Length ? index + 1 : index;
            if (a == b)
                return new Vector3(0f, 0f, zScale > 0f ? 1f : 0f);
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
            Vector3 planarTangent = new Vector3(
                tangent.x, 0f, tangent.z);
            if (planarTangent.sqrMagnitude > LengthEpsilon)
            {
                side = Vector3.Cross(Vector3.up, planarTangent).normalized;
            }
            else if (Math.Abs(tangent.y) > LengthEpsilon)
            {
                side = Vector3.Cross(tangent, Vector3.forward).normalized;
            }
            else
            {
                side = previousSide;
            }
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
            float fast = (float)Math.Sin(t * Math.PI * 0.5);
            float slow =
                (float)(1.0 - Math.Cos(t * Math.PI * 0.5));
            switch (ease)
            {
                case 1: // si: X=sine-in, Y=linear
                    x = fast;
                    y = t;
                    return;
                case 2: // so: X=sine-out, Y=linear
                    x = slow;
                    y = t;
                    return;
                case 3: // sisi
                    x = fast;
                    y = fast;
                    return;
                case 4: // siso
                    x = fast;
                    y = slow;
                    return;
                case 5: // sosi
                    x = slow;
                    y = fast;
                    return;
                case 6: // soso
                    x = slow;
                    y = slow;
                    return;
                case EaseB:
                    if (t <= 0.5f)
                    {
                        x = y = (float)(
                            (1.0 - Math.Cos(t * Math.PI)) * 0.5);
                        return;
                    }
                    x = y = (float)(
                        0.5 + Math.Sin((t * 2.0 - 1.0) * Math.PI * 0.5) *
                        0.5);
                    return;
                default:
                    x = y = t;
                    return;
            }
        }

        private static float SmoothStep(float a, float b, float x)
        {
            if (Math.Abs(b - a) < 1e-9f) return x >= b ? 1f : 0f;
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static float ReadY(IntPtr track, int offset)
        {
            return BitConverter.Int32BitsToSingle(
                Marshal.ReadInt32(track + offset + 4));
        }

        private static bool EnsureResources()
        {
            if (_resourcesReady)
                return _material != null &&
                       _material.Pointer != IntPtr.Zero;
            if (!TrackFadeShaderPolicy.ResourcesReady(out _)) return false;
            try
            {
                Shader shader = Shader.Find("Unlit/StenciledUnlitSprite");
                if (shader == null)
                    shader = Shader.Find(
                        "Universal Render Pipeline/Unlit");
                if (shader == null)
                    shader = Shader.Find("Sprites/Default");
                if (shader == null)
                    shader = Shader.Find("UI/Default");
                if (shader == null)
                {
                    _resourcesReady = true;
                    return false;
                }
                _edgeTexture = CreateEdgeTexture(64);
                _material = new Material(shader)
                {
                    name = "IFCE_LineMaterial",
                };
                _material.mainTexture = _edgeTexture;
                _material.SetTexture("_MainTex", _edgeTexture);
                _material.SetTexture("_BaseMap", _edgeTexture);
                _material.SetColor("_Color", Color.white);
                _material.SetColor("_BaseColor", Color.white);
                _material.SetFloat("_Stencil", 0f);
                _material.SetFloat("_ZTest", 8f);
                _material.SetInt("_ZTest", 8);
                _material.SetFloat("_ZWrite", 0f);
                _material.SetInt("_ZWrite", 0);
                _material.SetFloat("_Cull", 0f);
                _material.SetInt("_Cull", 0);
                _material.SetFloat("_SrcBlend", 5f);
                _material.SetFloat("_DstBlend", 10f);
                _material.SetFloat("_SrcBlendAlpha", 1f);
                _material.SetFloat("_DstBlendAlpha", 10f);
                _material.SetFloat("_Surface", 1f);
                _material.SetFloat("_Blend", 0f);
                _material.SetFloat("_AlphaClip", 0f);
                _material.SetFloat("_QueueControl", -1f);
                if (!TrackFadeShaderPolicy.TryAdmit(_material, out bool transparentKeyword, out string materialError))
                    throw new InvalidOperationException(materialError);
                if (transparentKeyword) _material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _material.renderQueue = 4000;
                _colorId = Shader.PropertyToID("_Color");
                _baseColorId = Shader.PropertyToID("_BaseColor");
                _supportsGroupAlpha = shader.name is "Unlit/StenciledUnlitSprite" or "Sprites/Default";
                _propertyIdsReady = true;
                _resourcesReady = true;
                return true;
            }
            catch (Exception e)
            {
                if (_errors++ < 10)
                    ChartExtMod.Log.Error(
                        "[ChartExt] line material create failed: " + e.Message);
                if (_material != null) UnityEngine.Object.Destroy(_material);
                if (_edgeTexture != null) UnityEngine.Object.Destroy(_edgeTexture);
                _material = null; _edgeTexture = null;
                _resourcesReady = true;
                return false;
            }
        }

        internal static Material GetSharedMaterial()
        {
            return EnsureResources() ? _material : null;
        }

        internal static bool SupportsSharedMaterialGroupAlpha(Material material) =>
            _supportsGroupAlpha && material != null && material == _material;

        internal static void ApplyRendererColor(
            MeshRenderer renderer, uint rgba, float groupAlpha)
        {
            if (!EnsureResources() ||
                renderer == null ||
                renderer.Pointer == IntPtr.Zero)
                return;
            if (_sharedColorBlock == null)
                _sharedColorBlock =
                    new MaterialPropertyBlock();
            float alpha = (rgba & 0xFF) / 255f;
            if (groupAlpha != 1f)
                alpha *= groupAlpha;
            Color color = new Color(
                ((rgba >> 24) & 0xFF) / 255f,
                ((rgba >> 16) & 0xFF) / 255f,
                ((rgba >> 8) & 0xFF) / 255f,
                alpha);
            _sharedColorBlock.Clear();
            _sharedColorBlock.SetColor(_colorId, color);
            _sharedColorBlock.SetColor(_baseColorId, color);
            renderer.SetPropertyBlock(_sharedColorBlock);
        }

        private static Texture2D CreateEdgeTexture(int size)
        {
            var texture = new Texture2D(
                size, 1, TextureFormat.RGBA32, false)
            {
                name = "IFCE_LineEdgeMask",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color[size];
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float a = SmoothStep(0f, 0.12f, u) *
                          SmoothStep(0f, 0.12f, 1f - u);
                pixels[x] = new Color(1f, 1f, 1f, a);
            }
            texture.SetPixels(new Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppStructArray<Color>(pixels));
            texture.Apply(false, false);
            return texture;
        }

        private static void ApplyColor(Visual visual, uint rgba, float groupAlpha)
        {
            if (!_propertyIdsReady || visual.Renderer == null)
                return;
            if (visual.HasLastRgba && visual.LastRgba == rgba && visual.LastGroupAlpha == groupAlpha)
                return;
            if (visual.Block == null)
                visual.Block = new MaterialPropertyBlock();
            float alpha = (rgba & 0xFF) / 255f;
            if (groupAlpha != 1f)
                alpha *= groupAlpha;
            Color color = new Color(
                ((rgba >> 24) & 0xFF) / 255f,
                ((rgba >> 16) & 0xFF) / 255f,
                ((rgba >> 8) & 0xFF) / 255f,
                alpha);
            visual.Block.Clear();
            visual.Block.SetColor(_colorId, color);
            visual.Block.SetColor(_baseColorId, color);
            visual.Renderer.SetPropertyBlock(visual.Block);
            visual.LastRgba = rgba;
            visual.LastGroupAlpha = groupAlpha;
            visual.HasLastRgba = true;
        }

        private static Visual Acquire(
            Il2Cppifapp.Game.Scenes.Game.Track track, int rows)
        {
            Visual visual = null;
            while (Pool.Count > 0)
            {
                Visual candidate = TakeFree(rows);
                if (Reusable(candidate)) { visual = candidate; break; }
                DestroyVisual(candidate);
            }
            visual ??= CreateVisual(track);
            if (visual == null) return null;
            try
            {
                visual.GameObject.SetActive(true);
                visual.HasLastRgba = false;
                return visual;
            }
            catch { DestroyVisual(visual); throw; }
        }

        private static Visual CreateVisual(
            Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            GameObject gameObject = null;
            Mesh mesh = null;
            try
            {
                gameObject = new GameObject("IFCE_Line");
                var filter = gameObject.AddComponent<MeshFilter>();
                var renderer = gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _material;
                renderer.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sortingOrder = 32767;
                mesh = new Mesh { name = "IFCE_LineRibbon" };
                filter.sharedMesh = mesh;
                Transform parent = track != null
                    ? track.notesContainer
                    : null;
                if ((parent == null ||
                     parent.Pointer == IntPtr.Zero) &&
                    track != null)
                    parent = track.transform;
                if (parent != null && parent.Pointer != IntPtr.Zero)
                {
                    gameObject.transform.SetParent(parent, false);
                    try
                    {
                        gameObject.layer =
                            parent.gameObject.layer;
                    }
                    catch { }
                }
                return new Visual
                {
                    GameObject = gameObject,
                    OwnerTrackId = _ownerTrackId,
                    OwnerParentId = _ownerParentId,
                    Generation = _generation,
                    Filter = filter,
                    Renderer = renderer,
                    Mesh = mesh,
                };
            }
            catch (Exception e)
            {
                try { if (mesh != null) UnityEngine.Object.Destroy(mesh); } catch { }
                try { if (gameObject != null) UnityEngine.Object.Destroy(gameObject); } catch { }
                if (_errors++ < 10)
                    ChartExtMod.Log.Error(
                        "[ChartExt] line object create failed: " + e.Message);
                return null;
            }
        }

        private static void Release(Visual visual)
        {
            if (visual == null) return;
            if (!Reusable(visual)) { DestroyVisual(visual); return; }
            try
            {
                visual.GameObject.SetActive(false);
                Pool.Add(visual);
            }
            catch
            {
                DestroyVisual(visual);
                if (_errors++ < 20) ChartExtMod.Log.Error("[ChartExt] line release failed; owned visual retired");
            }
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
        }
    }
}
