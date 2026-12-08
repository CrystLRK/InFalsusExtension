using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes.Game;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Scenes.Game;
#endif
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// Presents the native pose of each unambiguous ordinary Hold lease in its
    /// author's flight direction after Track finishes judging/render preparation.
    /// The native pool, Hold geometry preparation, and lane feedback still run.
    /// </summary>
    internal static class OrdinaryHoldVisualRuntime
    {
        private const string SupportedAssembly =
            "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        // Steam 1.0.7: Track._pMA/_PMA/_qMA and _Lg<T>._EIA (active leases).
        private const int ActiveQueue = 0x28;
        private const int QueueItems = 0x10;
        private const int QueueHead = 0x18;
        private const int QueueCount = 0x20;
        private const int QueueVersion = 0x24;
        private const int LeaseStride = 0x20;
        private const int LeaseGameObject = 0x08;
        private const int LeaseTransform = 0x10;
        private const int LeaseHold = 0x18;

        private static readonly Pool[] Pools = { new Pool(0x270), new Pool(0x278), new Pool(0x280) };
        private static IntPtr _track;
        private static int _generation, _compileGeneration, _errors;

        private readonly record struct Target(long Id, int Start, int End);

        private sealed class Pool
        {
            internal readonly int Offset;
            internal readonly List<Target> Targets = new();
            internal readonly List<HoldNoteV2> Leases = new();
            internal readonly HashSet<IntPtr> Seen = new();
            internal readonly List<Presentation> Presentations = new();
            internal readonly List<Presentation> Active = new();
            internal IntPtr Queue;
            internal int Version;

            internal Pool(int offset) { Offset = offset; }

            internal void EndPresentation()
            {
                foreach (var item in Active)
                {
                    try { item.EndPresentation(); }
                    catch (Exception error) { Report(error); }
                }
                Active.Clear();
                Targets.Clear();
                Leases.Clear();
                Seen.Clear();
            }
        }

        private sealed class Presentation
        {
            internal Output Output;
            internal Source Bound, Muted;

            internal void EndPresentation()
            {
                var previous = Muted;
                Muted = null;
                try { previous?.SetMuted(false); }
                finally { Output?.SetActive(false); }
            }
        }

        internal static void BeginFrame(Track track)
        {
            try
            {
                foreach (Pool pool in Pools)
                {
                    pool.Queue = IntPtr.Zero;
                    pool.EndPresentation();
                }
                IntPtr currentTrack = track?.Pointer ?? IntPtr.Zero;
                if (_track != currentTrack || _generation != ChartExtState.ChartGeneration ||
                    _compileGeneration != ChartExtState.CompileGeneration)
                {
                    Reset();
                    _track = currentTrack;
                    _generation = ChartExtState.ChartGeneration;
                    _compileGeneration = ChartExtState.CompileGeneration;
                }

                if (currentTrack == IntPtr.Zero || !TimingGroupRuntime.Active ||
                    (ChartExtState.TimingGroupAngles.Count == 0 && !ChartExtState.HasGroupAlphaTargets) ||
                    !BuildProfile.Supports(NativeCapability.TimingGroup) ||
                    !string.Equals(BuildProfile.Current?.GameAssemblyHash, SupportedAssembly,
                        StringComparison.OrdinalIgnoreCase))
                    return;

                foreach (Pool pool in Pools)
                {
                    pool.Queue = ReadActiveQueue(currentTrack, pool.Offset);
                    if (pool.Queue != IntPtr.Zero)
                        pool.Version = Marshal.ReadInt32(pool.Queue + QueueVersion);
                }
            }
            catch (Exception error)
            {
                foreach (Pool pool in Pools)
                    pool.Queue = IntPtr.Zero;
                Report(error);
            }
        }

        internal static void Present(Track track)
        {
            if (Pools[0].Queue == IntPtr.Zero && Pools[1].Queue == IntPtr.Zero &&
                Pools[2].Queue == IntPtr.Zero)
                return;
            if (track == null || track.Pointer != _track ||
                _generation != ChartExtState.ChartGeneration ||
                _compileGeneration != ChartExtState.CompileGeneration)
                return;

            try
            {
                if (!CollectTargets(track))
                    return;
                PresentPool(track, Pools[0], track.holdNotePrefab, 0f, false);
                PresentPool(track, Pools[1], track.sideHoldNotePrefab,
                    ReadZ(NativeLayoutCatalog.Track.SideLeftPosition), true);
                PresentPool(track, Pools[2], track.sideHoldNoteAltPrefab,
                    ReadZ(NativeLayoutCatalog.Track.SideRightPosition), true);
            }
            catch (Exception error) { Report(error); }
            finally
            {
                foreach (Pool pool in Pools)
                    pool.Queue = IntPtr.Zero;
            }
        }

        private static void PresentPool(Track track, Pool pool, GameObject prefab, float landingZ, bool side)
        {
            if (pool.Targets.Count == 0 || pool.Queue == IntPtr.Zero ||
                ReadActiveQueue(_track, pool.Offset) != pool.Queue ||
                Marshal.ReadInt32(pool.Queue + QueueVersion) == pool.Version ||
                !ReadLeases(pool))
                return;

            var parent = track.notesContainer;
            if (parent == null)
                return;

            // Track iterates this side's spawn span from first to last and
            // adds exactly one lease per Hold dispatch to this side's FIFO.
            // ReadLeases checks the entire queue before replacing any output.
            for (int i = 0; i < pool.Targets.Count; i++)
            {
                if (!TryGetPresentation(pool.Targets[i], out Vector3 axis, out int alphaGroup))
                    continue;
                var hold = pool.Leases[i];
                if (hold.transform.parent != parent || !hold.gameObject.activeInHierarchy)
                    continue;

                int index = pool.Active.Count;
                if (index == pool.Presentations.Count)
                    pool.Presentations.Add(new Presentation());
                var item = pool.Presentations[index];
                try
                {
                    if (item.Bound == null || item.Bound.Hold.Pointer != hold.Pointer)
                        item.Bound = Source.TryBind(hold, side);
                    if (item.Bound == null || !item.Bound.CanPresent())
                        continue;
                    item.Output ??= Output.TryCreate(prefab, parent, side);
                    float opacity = alphaGroup > 0
                        ? ChartExtState.GroupAlphaAt(alphaGroup, TimingGroupRuntime.CurrentMs()) : 1f;
                    if (item.Output == null || !item.Output.CopyFrom(item.Bound, axis, landingZ, alphaGroup > 0, opacity))
                        continue;

                    item.Muted = item.Bound;
                    item.Muted.SetMuted(true);
                    item.Output.SetActive(true);
                    pool.Active.Add(item);
                }
                catch (Exception error)
                {
                    try { item.EndPresentation(); }
                    catch (Exception cleanupError) { Report(cleanupError); }
                    Report(error);
                }
            }
        }

        internal static void Reset()
        {
            _track = IntPtr.Zero;
            foreach (Pool pool in Pools)
            {
                pool.Queue = IntPtr.Zero;
                try { pool.EndPresentation(); }
                catch (Exception error) { Report(error); }
                foreach (var item in pool.Presentations)
                {
                    try
                    {
                        item.EndPresentation();
                        item.Output?.Dispose();
                    }
                    catch (Exception error) { Report(error); }
                }
                pool.Presentations.Clear();
            }
        }

        private static float ReadZ(int offset) =>
            BitConverter.Int32BitsToSingle(Marshal.ReadInt32(_track + offset + 8));

        private static IntPtr ReadActiveQueue(IntPtr track, int poolOffset)
        {
            IntPtr pool = Marshal.ReadIntPtr(track + poolOffset);
            return pool == IntPtr.Zero ? IntPtr.Zero : Marshal.ReadIntPtr(pool + ActiveQueue);
        }

        private static bool ReadLeases(Pool pool)
        {
            IntPtr queue = pool.Queue;
            int count = Marshal.ReadInt32(queue + QueueCount);
            IntPtr array = Marshal.ReadIntPtr(queue + QueueItems);
            if (count != pool.Targets.Count || array == IntPtr.Zero)
                return false;

            int capacity = Marshal.ReadInt32(array + NativeLayoutCatalog.ArrayLengthOffset);
            int index = Marshal.ReadInt32(queue + QueueHead);
            if (capacity < count || (uint)index >= (uint)capacity)
                return false;

            for (int i = 0; i < count; i++)
            {
                IntPtr item = array + NativeLayoutCatalog.ArrayDataOffset + index * LeaseStride;
                IntPtr component = Marshal.ReadIntPtr(item + LeaseHold);
                if (component == IntPtr.Zero || !pool.Seen.Add(component))
                    return false;
                var hold = new HoldNoteV2(component);
                if (hold.gameObject == null || hold.transform == null ||
                    hold.gameObject.Pointer != Marshal.ReadIntPtr(item + LeaseGameObject) ||
                    hold.transform.Pointer != Marshal.ReadIntPtr(item + LeaseTransform))
                    return false;
                pool.Leases.Add(hold);
                if (++index == capacity) index = 0;
            }
            return true;
        }

        private static bool CollectTargets(Track track)
        {
            var spawn = track._QnA;
            var sides = LogicalNotePlayer._Qe?._ve?._vC;
            if (spawn == null || sides == null)
                return false;

            // Native Track dispatches center/left/right separately. Only
            // cases 1/3/5 lease from these three Hold pools.
            for (int side = 1; side <= Pools.Length; side++)
            {
                var pool = Pools[side - 1];
                var key = (Il2Cpp_b._CA)side;
                if (!spawn.ContainsKey(key))
                    continue;
                var list = spawn[key];
                if (list == null || list.Pointer == IntPtr.Zero)
                    continue;
                int count = Marshal.ReadInt32(list.Pointer + NativeLayoutCatalog.Runtime.ListCount);
                if (count == 0)
                    continue;
                IntPtr items = Marshal.ReadIntPtr(list.Pointer + NativeLayoutCatalog.Runtime.ListItems);
                if (count < 0 || items == IntPtr.Zero ||
                    count > Marshal.ReadInt32(items + NativeLayoutCatalog.ArrayLengthOffset) ||
                    !sides.ContainsKey(key))
                    return false;
                var compiled = sides[key];
                var notes = compiled?._ye;
                if (notes == null)
                    return false;
                int noteCount = Math.Min(compiled._ze, notes.Length);
                IntPtr positions = items + NativeLayoutCatalog.ArrayDataOffset;
                for (int i = 0; i < count; i++)
                {
                    int position = Marshal.ReadInt32(positions + i * sizeof(int));
                    if ((uint)position >= (uint)noteCount)
                        return false;
                    var note = notes[position];
                    if ((int)note._be != 2)
                        continue;
                    IntPtr sideBase = NativeNoteSlotTable.SlotBase(side);
                    if (sideBase == IntPtr.Zero)
                        return false;
                    IntPtr native = sideBase + position * NativeLayoutCatalog.NoteStride;
                    if (Marshal.ReadInt64(native + NativeLayoutCatalog.Note.Id) != note._ZD)
                        return false;
                    pool.Targets.Add(new Target(note._ZD, note._Be, note._ce));
                }
            }
            return true;
        }

        private static bool TryGetPresentation(Target target, out Vector3 axis, out int alphaGroup)
        {
            axis = Vector3.forward;
            alphaGroup = 0;
            if (target.End <= target.Start || SceneControlRuntime.IsNoteHidden(target.Id))
                return false;
            int group = ChartExtState.TimingGroupOf(target.Id);
            if (group <= 0 || TimingGroupRuntime.HasNegativeSegment(group, target.Start, target.End))
                return false;
            bool angled = GroupPointFlight.TryGetAxis(group, out Vector3 flightAxis);
            if (angled) axis = flightAxis;
            if (ChartExtState.HasGroupAlphaTarget(group)) alphaGroup = group;
            return angled || alphaGroup > 0;
        }

        private sealed class Source
        {
            internal const int BodyPartCount = 3;
            internal readonly HoldNoteV2 Hold;
            internal readonly Transform Root, Body, Segments;
            internal readonly Part[] Parts;

            private Source(HoldNoteV2 hold, Transform body, Transform segments, Part[] parts)
            {
                Hold = hold;
                Root = hold.transform;
                Body = body;
                Segments = segments;
                Parts = parts;
            }

            internal static Source TryBind(HoldNoteV2 hold, bool side)
            {
                var left = hold.leftGuideObjects;
                var right = hold.rightGuideObjects;
                int leftCount = left?.Length ?? 0;
                int rightCount = right?.Length ?? 0;
                int guides = leftCount + rightCount;
                if (guides != (side ? 2 : 0))
                    return null;
                var parts = new Part[BodyPartCount + guides];
                parts[0] = FromRenderer(hold.frontMeshRenderer);
                parts[1] = FromRenderer(hold.middleMeshRenderer);
                parts[2] = FromRenderer(hold.backMeshRenderer);
                if (!parts[0].IsValid || !parts[1].IsValid || !parts[2].IsValid)
                    return null;
                Transform segments = parts[0].Transform.parent;
                Transform body = segments == null ? null : segments.parent;
                if (body == null || body.parent != hold.transform ||
                    parts[1].Transform.parent != segments || parts[2].Transform.parent != segments ||
                    segments.childCount != parts.Length || body.childCount != 1 ||
                    hold.transform.childCount != 1 ||
                    !BindGuides(left, parts, BodyPartCount, segments) ||
                    !BindGuides(right, parts, BodyPartCount + leftCount, segments))
                    return null;

                var all = hold.gameObject.GetComponentsInChildren<Renderer>(true);
                return all != null && all.Length == parts.Length
                    ? new Source(hold, body, segments, parts) : null;
            }

            private static Part FromRenderer(MeshRenderer renderer) =>
                renderer == null ? default : new Part(renderer.GetComponent<MeshFilter>(), renderer);

            private static bool BindGuides(Il2CppReferenceArray<GameObject> guides, Part[] parts,
                int start, Transform segments)
            {
                for (int i = 0; guides != null && i < guides.Length; i++)
                {
                    GameObject guide = guides[i];
                    if (guide == null || guide.transform.parent != segments)
                        return false;
                    var part = new Part(guide.GetComponent<MeshFilter>(), guide.GetComponent<MeshRenderer>());
                    if (!part.IsValid)
                        return false;
                    parts[start + i] = part;
                }
                return true;
            }

            internal bool CanPresent()
            {
                for (int i = 0; i < Parts.Length; i++)
                    if (Parts[i].Renderer == null || Parts[i].Renderer.forceRenderingOff)
                        return false;
                return true;
            }

            internal void SetMuted(bool muted)
            {
                for (int i = 0; i < Parts.Length; i++)
                {
                    var renderer = Parts[i].Renderer;
                    if (renderer == null)
                        continue;
                    if (muted)
                        renderer.forceRenderingOff = true;
                    else
                    {
                        try { renderer.forceRenderingOff = false; }
                        catch (Exception error) { Report(error); }
                    }
                }
            }
        }

        private readonly struct Part
        {
            internal readonly MeshFilter Filter;
            internal readonly MeshRenderer Renderer;
            internal Transform Transform => Filter.transform;

            internal Part(MeshFilter filter, MeshRenderer renderer)
            {
                Filter = filter;
                Renderer = renderer;
            }

            internal bool IsValid => Filter != null && Renderer != null &&
                Filter.transform == Renderer.transform && Filter.transform.childCount == 0 &&
                Renderer.sharedMaterials?.Length == 1;
        }

        private sealed class Output
        {
            private readonly GameObject _root;
            private readonly Transform _outer, _inner, _nativeRoot, _body, _segments;
            private readonly Transform _guideRoot, _guideBody, _guideSegments;
            private readonly Part[] _parts;
            private readonly Material[] _bodySources = new Material[Source.BodyPartCount];
            private readonly Material[] _bodyCopies = new Material[Source.BodyPartCount];
            private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
            private Vector3 _axis;

            private Output(GameObject root, Source template, bool side)
            {
                _root = root;
                _outer = Child(root.transform, "FlightScale");
                _inner = Child(_outer, "FlightBasis");
                _nativeRoot = Child(_inner, "NativeHoldRoot");
                _body = Child(_nativeRoot, "Body");
                _segments = Child(_body, "ABC");
                if (side)
                {
                    _guideRoot = Child(root.transform, "NativeGuideRoot");
                    _guideBody = Child(_guideRoot, "GuideBody");
                    _guideSegments = Child(_guideBody, "Guides");
                }
                _parts = new Part[template.Parts.Length];
                for (int i = 0; i < _parts.Length; i++)
                {
                    var part = template.Parts[i];
                    if (part.Filter.gameObject.GetComponents<Component>().Length != 3)
                        throw new InvalidOperationException("unexpected Hold part components");
                    Transform parent = i < Source.BodyPartCount ? _segments : _guideSegments;
                    var clone = UnityEngine.Object.Instantiate(part.Filter.gameObject, parent, false);
                    _parts[i] = new Part(clone.GetComponent<MeshFilter>(), clone.GetComponent<MeshRenderer>());
                }
            }

            internal static Output TryCreate(GameObject prefab, Transform parent, bool side)
            {
                var hold = prefab == null ? null : prefab.GetComponent<HoldNoteV2>();
                var template = hold == null ? null : Source.TryBind(hold, side);
                if (template == null)
                    return null;
                var root = new GameObject("IFCE_OrdinaryHold");
                try
                {
                    root.SetActive(false);
                    root.transform.SetParent(parent, false);
                    return new Output(root, template, side);
                }
                catch
                {
                    VisualNoteObjectUtil.Destroy(root);
                    throw;
                }
            }

            internal bool CopyFrom(Source source, Vector3 axis, float landingZ, bool useOpacity, float opacity)
            {
                if (!_axis.Equals(axis))
                    SetFlightBasis(axis);
                Vector3 position = source.Root.localPosition;
                _root.transform.localPosition = GroupPointFlight.Apply(position, landingZ, position.z - landingZ, axis);
                _nativeRoot.localRotation = source.Root.localRotation;
                _nativeRoot.localScale = source.Root.localScale;
                CopyTransform(source.Body, _body);
                CopyTransform(source.Segments, _segments);
                if (_guideRoot != null)
                {
                    _guideRoot.localRotation = source.Root.localRotation;
                    _guideRoot.localScale = source.Root.localScale;
                    CopyTransform(source.Body, _guideBody);
                    CopyTransform(source.Segments, _guideSegments);
                }
                for (int i = 0; i < _parts.Length; i++)
                {
                    Part from = source.Parts[i];
                    Part to = _parts[i];
                    var material = from.Renderer.sharedMaterial;
                    bool visible = from.Renderer.enabled && from.Renderer.gameObject.activeInHierarchy;
                    if (visible && (from.Filter.sharedMesh == null || material == null))
                        return false;
                    to.Renderer.enabled = visible && opacity != 0f;
                    if (!visible)
                        continue;

                    CopyTransform(from.Transform, to.Transform);
                    to.Renderer.gameObject.layer = from.Renderer.gameObject.layer;
                    to.Renderer.sortingLayerID = from.Renderer.sortingLayerID;
                    to.Renderer.sortingOrder = from.Renderer.sortingOrder;
                    to.Filter.sharedMesh = from.Filter.sharedMesh;
                    _properties.Clear();
                    from.Renderer.GetPropertyBlock(_properties);
                    Material output = material;
                    if (useOpacity)
                    {
                        if (i < Source.BodyPartCount)
                        {
                            if (_bodySources[i] != material || _bodyCopies[i] == null)
                            {
                                var copy = OwnedHoldOpacity.TryCopyBody(material);
                                if (copy == null) return false;
                                if (_bodyCopies[i] != null) UnityEngine.Object.Destroy(_bodyCopies[i]);
                                _bodyCopies[i] = copy;
                                _bodySources[i] = material;
                            }
                            output = _bodyCopies[i];
                            OwnedHoldOpacity.CopyBodyInputs(material, output);
                            _properties.SetFloat(OwnedHoldOpacity.OpacityProperty, opacity);
                        }
                        else
                        {
                            if (!OwnedHoldOpacity.Matches(material, false)) return false;
                            OwnedHoldOpacity.SetGuideOpacity(_properties, material, opacity);
                        }
                    }
                    to.Renderer.sharedMaterial = output;
                    to.Renderer.SetPropertyBlock(_properties);
                }
                return true;
            }

            private void SetFlightBasis(Vector3 axis)
            {
                _axis = axis;
                Vector3 lateral = new Vector3(axis.x, axis.y, 0f);
                if (lateral.sqrMagnitude == 0f)
                {
                    _outer.localRotation = Quaternion.identity;
                    _outer.localScale = new Vector3(1f, 1f, axis.z);
                    _inner.localRotation = Quaternion.identity;
                    return;
                }

                // Preserve both transverse axes and map the longitudinal one
                // to the authored axis using rotation, signed scale, rotation.
                Vector3 across = lateral.normalized;
                Vector3 perpendicular = Vector3.Cross(Vector3.forward, across);
                Vector3 diagonal = across + axis;
                float stretch = diagonal.magnitude * 0.7071067811865475f;
                _outer.localRotation =
                    Quaternion.LookRotation(Vector3.Cross(diagonal, perpendicular), perpendicular);
                _outer.localScale = new Vector3(stretch, 1f, axis.z / stretch);
                _inner.localRotation = Quaternion.Inverse(
                    Quaternion.LookRotation(Vector3.forward - across, perpendicular));
            }

            internal void SetActive(bool active)
            {
                if (_root != null && _root.activeSelf != active)
                    _root.SetActive(active);
            }

            internal void Dispose()
            {
                SetActive(false);
                VisualNoteObjectUtil.Destroy(_root);
                foreach (Material material in _bodyCopies)
                    if (material != null) UnityEngine.Object.Destroy(material);
            }

            private static Transform Child(Transform parent, string name)
            {
                var child = new GameObject(name).transform;
                child.SetParent(parent, false);
                return child;
            }

            private static void CopyTransform(Transform source, Transform target)
            {
                target.localPosition = source.localPosition;
                target.localRotation = source.localRotation;
                target.localScale = source.localScale;
            }
        }

        private static void Report(Exception error)
        {
            if (_errors++ < 10)
                ChartExtMod.Log.Warning("[ChartExt] ordinary Hold visual unavailable: " + error.Message);
        }
    }
}
