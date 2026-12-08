using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes.Game;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// Presents the native pose of one unambiguous central Hold lease in its
    /// author's flight direction after Track finishes judging/render preparation.
    /// The native pool, Hold geometry preparation, and lane feedback still run.
    /// </summary>
    internal static class OrdinaryCentralHoldVisualRuntime
    {
        private const string SupportedAssembly =
            "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        // Steam 1.0.7: Track._pMA and _Lg<T>._EIA (active leases).
        private const int CentralPool = 0x270;
        private const int ActiveQueue = 0x28;
        private const int QueueItems = 0x10;
        private const int QueueHead = 0x18;
        private const int QueueCount = 0x20;
        private const int QueueVersion = 0x24;
        private const int LeaseStride = 0x20;
        private const int LeaseGameObject = 0x08;
        private const int LeaseTransform = 0x10;
        private const int LeaseHold = 0x18;

        private static readonly List<double> Breakpoints = new List<double>(8);
        private static IntPtr _track, _queue;
        private static int _queueVersion, _generation, _compileGeneration, _errors;
        private static Output _output;
        private static Source _boundSource, _mutedSource;

        internal static void BeginFrame(Track track)
        {
            _queue = IntPtr.Zero;
            try
            {
                RestoreOriginal();
                _output?.SetActive(false);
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
                    ChartExtState.TimingGroupAngles.Count == 0 ||
                    !BuildProfile.Supports(NativeCapability.TimingGroup) ||
                    !string.Equals(BuildProfile.Current?.GameAssemblyHash, SupportedAssembly,
                        StringComparison.OrdinalIgnoreCase))
                    return;

                _queue = ReadActiveQueue(currentTrack);
                if (_queue != IntPtr.Zero)
                    _queueVersion = Marshal.ReadInt32(_queue + QueueVersion);
            }
            catch (Exception error)
            {
                _queue = IntPtr.Zero;
                Report(error);
            }
        }

        internal static void Present(Track track)
        {
            IntPtr queue = _queue;
            _queue = IntPtr.Zero;
            if (queue == IntPtr.Zero || track == null || track.Pointer != _track ||
                _generation != ChartExtState.ChartGeneration ||
                _compileGeneration != ChartExtState.CompileGeneration)
                return;

            try
            {
                // A stale active queue after an early Track return cannot grant a lease.
                if (ReadActiveQueue(_track) != queue ||
                    Marshal.ReadInt32(queue + QueueVersion) == _queueVersion ||
                    !TryGetLease(queue, out var hold) ||
                    !TryGetTarget(track, out Vector3 axis))
                    return;

                var parent = track.notesContainer;
                if (parent == null || hold.transform.parent != parent ||
                    !hold.gameObject.activeInHierarchy)
                    return;

                if (_boundSource == null || _boundSource.Hold != hold)
                    _boundSource = Source.TryBind(hold);
                if (_boundSource == null || !_boundSource.CanPresent())
                    return;

                _output ??= Output.TryCreate(track.holdNotePrefab, parent);
                if (_output == null || !_output.CopyFrom(_boundSource, axis))
                    return;

                // Both trees are prepared before changing which renderer submits.
                // Keep the original live for the rest of Track and for its next lease.
                _mutedSource = _boundSource;
                _mutedSource.SetMuted(true);
                _output.SetActive(true);
            }
            catch (Exception error)
            {
                try { RestoreOriginal(); }
                finally { _output?.SetActive(false); }
                Report(error);
            }
        }

        internal static void Reset()
        {
            _queue = IntPtr.Zero;
            try { RestoreOriginal(); }
            finally
            {
                _boundSource = null;
                _output?.Dispose();
                _output = null;
                _track = IntPtr.Zero;
            }
        }

        private static void RestoreOriginal()
        {
            var source = _mutedSource;
            _mutedSource = null;
            source?.SetMuted(false);
        }

        private static IntPtr ReadActiveQueue(IntPtr track)
        {
            IntPtr pool = Marshal.ReadIntPtr(track + CentralPool);
            return pool == IntPtr.Zero ? IntPtr.Zero : Marshal.ReadIntPtr(pool + ActiveQueue);
        }

        private static bool TryGetLease(IntPtr queue, out HoldNoteV2 hold)
        {
            hold = null;
            if (Marshal.ReadInt32(queue + QueueCount) != 1)
                return false;
            IntPtr array = Marshal.ReadIntPtr(queue + QueueItems);
            int head = Marshal.ReadInt32(queue + QueueHead);
            if (array == IntPtr.Zero || head < 0 ||
                head >= Marshal.ReadInt32(array + NativeLayoutCatalog.ArrayLengthOffset))
                return false;
            IntPtr item = array + NativeLayoutCatalog.ArrayDataOffset + head * LeaseStride;
            IntPtr component = Marshal.ReadIntPtr(item + LeaseHold);
            if (component == IntPtr.Zero)
                return false;
            var candidate = new HoldNoteV2(component);
            if (candidate.gameObject == null || candidate.transform == null ||
                candidate.gameObject.Pointer != Marshal.ReadIntPtr(item + LeaseGameObject) ||
                candidate.transform.Pointer != Marshal.ReadIntPtr(item + LeaseTransform))
                return false;
            hold = candidate;
            return true;
        }

        private static bool TryGetTarget(Track track, out Vector3 axis)
        {
            axis = default;
            var spawn = track._QnA;
            var sides = LogicalNotePlayer._Qe?._ve?._vC;
            if (spawn == null || sides == null)
                return false;

            long id = 0;
            int start = 0, end = 0, lane = 0;
            bool found = false;
            // Do not infer identity from queue ordering. Even a second side Hold
            // leaves this first implementation on the original render path.
            for (int side = 0; side < NativeLayoutCatalog.SideCount; side++)
            {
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
                    if (found)
                        return false;
                    found = true;
                    id = note._ZD;
                    start = note._Be;
                    end = note._ce;
                    IntPtr sideBase = NativeNoteSlotTable.SlotBase(side);
                    if (sideBase == IntPtr.Zero)
                        return false;
                    IntPtr native = sideBase + position * NativeLayoutCatalog.NoteStride;
                    if (Marshal.ReadInt64(native + NativeLayoutCatalog.Note.Id) != id)
                        return false;
                    lane = Marshal.ReadInt32(native + NativeLayoutCatalog.Note.Lane);
                }
            }

            if (!found || lane < 1 || lane > 4 || end <= start ||
                SceneControlRuntime.IsNoteHidden(id))
                return false;
            int group = ChartExtState.TimingGroupOf(id);
            if (group <= 0 || !GroupPointFlight.TryGetAxis(group, out axis) ||
                !(TimingGroupRuntime.SpeedAt(group, start) > 0.0))
                return false;
            Breakpoints.Clear();
            TimingGroupRuntime.AppendVisualBreakpoints(group, start, end, Breakpoints);
            for (int i = 0; i < Breakpoints.Count; i++)
                if (!(TimingGroupRuntime.SpeedAt(group, Breakpoints[i]) > 0.0))
                    return false;
            return true;
        }

        private sealed class Source
        {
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

            internal static Source TryBind(HoldNoteV2 hold)
            {
                var parts = new[]
                {
                    new Part(hold.frontMeshFilter, hold.frontMeshRenderer),
                    new Part(hold.middleMeshFilter, hold.middleMeshRenderer),
                    new Part(hold.backMeshFilter, hold.backMeshRenderer),
                };
                if (!parts[0].IsValid || !parts[1].IsValid || !parts[2].IsValid)
                    return null;
                Transform segments = parts[0].Transform.parent;
                Transform body = segments == null ? null : segments.parent;
                if (body == null || body.parent != hold.transform ||
                    parts[1].Transform.parent != segments || parts[2].Transform.parent != segments ||
                    segments.childCount != parts.Length || body.childCount != 1 ||
                    hold.transform.childCount != 1)
                    return null;

                var all = hold.gameObject.GetComponentsInChildren<Renderer>(true);
                return all != null && all.Length == parts.Length
                    ? new Source(hold, body, segments, parts) : null;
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
            private readonly Transform _inner, _nativeRoot, _body, _segments;
            private readonly Part[] _parts;
            private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
            private Vector3 _axis;

            private Output(GameObject root, Source template)
            {
                _root = root;
                _inner = Child(root.transform, "FlightBasis");
                _nativeRoot = Child(_inner, "NativeHoldRoot");
                _body = Child(_nativeRoot, "Body");
                _segments = Child(_body, "ABC");
                _parts = new Part[template.Parts.Length];
                for (int i = 0; i < _parts.Length; i++)
                {
                    var part = template.Parts[i];
                    if (part.Filter.gameObject.GetComponents<Component>().Length != 3)
                        throw new InvalidOperationException("unexpected Hold part components");
                    var clone = UnityEngine.Object.Instantiate(part.Filter.gameObject, _segments, false);
                    _parts[i] = new Part(clone.GetComponent<MeshFilter>(), clone.GetComponent<MeshRenderer>());
                }
            }

            internal static Output TryCreate(GameObject prefab, Transform parent)
            {
                var hold = prefab == null ? null : prefab.GetComponent<HoldNoteV2>();
                var template = hold == null ? null : Source.TryBind(hold);
                if (template == null)
                    return null;
                var root = new GameObject("IFCE_OrdinaryCentralHold");
                try
                {
                    root.SetActive(false);
                    root.transform.SetParent(parent, false);
                    return new Output(root, template);
                }
                catch
                {
                    VisualNoteObjectUtil.Destroy(root);
                    throw;
                }
            }

            internal bool CopyFrom(Source source, Vector3 axis)
            {
                if (!_axis.Equals(axis))
                    SetFlightBasis(axis);
                Vector3 position = source.Root.localPosition;
                _root.transform.localPosition = GroupPointFlight.Apply(position, 0f, position.z, axis);
                _nativeRoot.localRotation = source.Root.localRotation;
                _nativeRoot.localScale = source.Root.localScale;
                CopyTransform(source.Body, _body);
                CopyTransform(source.Segments, _segments);
                for (int i = 0; i < _parts.Length; i++)
                {
                    Part from = source.Parts[i];
                    Part to = _parts[i];
                    bool visible = from.Renderer.enabled && from.Renderer.gameObject.activeInHierarchy;
                    if (visible && (from.Filter.sharedMesh == null || from.Renderer.sharedMaterial == null))
                        return false;
                    to.Renderer.enabled = visible;
                    if (!visible)
                        continue;

                    CopyTransform(from.Transform, to.Transform);
                    to.Renderer.gameObject.layer = from.Renderer.gameObject.layer;
                    to.Renderer.sortingLayerID = from.Renderer.sortingLayerID;
                    to.Renderer.sortingOrder = from.Renderer.sortingOrder;
                    to.Filter.sharedMesh = from.Filter.sharedMesh;
                    to.Renderer.sharedMaterial = from.Renderer.sharedMaterial;
                    _properties.Clear();
                    from.Renderer.GetPropertyBlock(_properties);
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
                    _root.transform.localRotation = Quaternion.identity;
                    _root.transform.localScale = new Vector3(1f, 1f, axis.z);
                    _inner.localRotation = Quaternion.identity;
                    return;
                }

                // Preserve both transverse axes and map the longitudinal one
                // to the authored axis using rotation, signed scale, rotation.
                Vector3 across = lateral.normalized;
                Vector3 perpendicular = Vector3.Cross(Vector3.forward, across);
                Vector3 diagonal = across + axis;
                float stretch = diagonal.magnitude * 0.7071067811865475f;
                _root.transform.localRotation =
                    Quaternion.LookRotation(Vector3.Cross(diagonal, perpendicular), perpendicular);
                _root.transform.localScale = new Vector3(stretch, 1f, axis.z / stretch);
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
                ChartExtMod.Log.Warning("[ChartExt] ordinary central Hold visual unavailable: " + error.Message);
        }
    }
}
