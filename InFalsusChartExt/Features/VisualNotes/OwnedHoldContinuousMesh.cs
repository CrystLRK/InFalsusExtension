using System;
using UnityEngine;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace InFalsusChartExt
{
    /// <summary>Complete target-only mesh preparation and update, native assets read-only.</summary>
    internal sealed class OwnedHoldContinuousMesh : IDisposable
    {
        private readonly MeshFilter _filter;
        private readonly MeshRenderer _renderer;
        private readonly Mesh _mesh;
        private readonly HoldTriangleGeometry _geometry;
        private readonly Il2CppStructArray<Vector3> _positions, _normals;
        private readonly Il2CppStructArray<Vector2> _uv;
        private readonly Il2CppStructArray<int> _indices;
        private int _lastCount;
        private bool _hasState;
        private CopiedHoldLayout.Segment _lastSegment;
        private double _lastScale;
        private float _lastRepeat, _lastConsumed;
        private Vector3 _lastFlightDelta;
        internal readonly float Length;

        internal OwnedHoldContinuousMesh(MeshFilter filter, MeshRenderer renderer, bool front, Mesh originalBack, int slabs)
        {
            _filter = filter; _renderer = renderer;
            Mesh source = filter?.sharedMesh;
            if (source == null || renderer == null || source.subMeshCount != 1) throw new InvalidOperationException("Owned Hold mesh contract is unavailable");
            var vertices = source.vertices; var normals = source.normals;
            var uv = originalBack != null ? originalBack.uv : source.uv;
            var indices = source.triangles;
            if (vertices.Length == 0 || normals.Length != vertices.Length || uv.Length != vertices.Length) throw new InvalidOperationException("Owned Hold vertex channels are incomplete");
            float minX = vertices[0].x, maxX = minX, minZ = vertices[0].z, maxZ = minZ;
            for (int i = 1; i < vertices.Length; i++)
            { minX = Math.Min(minX, vertices[i].x); maxX = Math.Max(maxX, vertices[i].x); minZ = Math.Min(minZ, vertices[i].z); maxZ = Math.Max(maxZ, vertices[i].z); }
            Length = maxZ - minZ;
            if (!(Length > 0)) throw new InvalidOperationException("Owned Hold segment has no length");
            var prepared = new HoldMeshVertex[vertices.Length]; var triangles = new int[indices.Length];
            for (int i = 0; i < prepared.Length; i++) prepared[i] = new HoldMeshVertex { Position = new Vector3(vertices[i].x - (minX + maxX) * .5f, vertices[i].y, vertices[i].z - (front ? maxZ : minZ)), Normal = normals[i], Uv = uv[i] };
            for (int i = 0; i < triangles.Length; i++) triangles[i] = indices[i];
            _geometry = new HoldTriangleGeometry(prepared, triangles, slabs);
            int capacity = _geometry.Output.Length;
            _positions = new Il2CppStructArray<Vector3>(capacity); _normals = new Il2CppStructArray<Vector3>(capacity);
            _uv = new Il2CppStructArray<Vector2>(capacity); _indices = new Il2CppStructArray<int>(capacity);
            _mesh = new Mesh { name = "IFCE_AuthoredHoldSegment" }; _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; _mesh.MarkDynamic();
            filter.sharedMesh = _mesh;
            filter.transform.localPosition = Vector3.zero; filter.transform.localRotation = Quaternion.identity; filter.transform.localScale = Vector3.one;
            renderer.sharedMaterial.SetFloat("_ModulateProgress", 0); renderer.sharedMaterial.SetInt("_Held", 0);
        }
        internal void Update(CopiedHoldLayout.Segment segment, SignedHoldVisualPath path, double scale,
            bool back, float repeat, float consumed, Transform trackParent, Vector3? trackFlightAxis)
        {
            Vector3 flightDelta = default;
            if (trackFlightAxis.HasValue && trackParent != null)
            {
                Transform transform = _filter.transform;
                float longitudinal = trackParent.InverseTransformVector(transform.TransformVector(Vector3.forward)).z;
                Vector3 deltaInTrack = (trackFlightAxis.Value - Vector3.forward) * longitudinal;
                flightDelta = transform.InverseTransformVector(trackParent.TransformVector(deltaInTrack));
            }
            if (_hasState && segment.Position == _lastSegment.Position && segment.Scale == _lastSegment.Scale && segment.Width == _lastSegment.Width && segment.Enabled == _lastSegment.Enabled &&
                scale == _lastScale && repeat == _lastRepeat && consumed == _lastConsumed &&
                _lastFlightDelta.Equals(flightDelta)) return;
            _hasState = true; _lastSegment = segment; _lastScale = scale; _lastRepeat = repeat; _lastConsumed = consumed;
            _lastFlightDelta = flightDelta;
            _geometry.Fill(segment, path, scale, back, repeat, consumed, flightDelta);
            int count = _geometry.Count;
            _renderer.enabled = count > 0;
            if (count == 0) return;
            for (int i = 0; i < count; i++) { var vertex = _geometry.Output[i]; _positions[i] = vertex.Position; _normals[i] = vertex.Normal; _uv[i] = vertex.Uv; _indices[i] = i; }
            for (int i = count; i < _lastCount; i++) _indices[i] = 0;
            _lastCount = count;
            _mesh.vertices = _positions; _mesh.normals = _normals; _mesh.uv = _uv; _mesh.triangles = _indices;
            Vector3 a = _geometry.Minimum, b = _geometry.Maximum;
            _mesh.bounds = new Bounds(new Vector3((a.x + b.x) * .5f, (a.y + b.y) * .5f, (a.z + b.z) * .5f), new Vector3(b.x - a.x, b.y - a.y, b.z - a.z));
        }
        public void Dispose() { if (_filter != null && _filter.sharedMesh == _mesh) _filter.sharedMesh = null; if (_mesh != null) UnityEngine.Object.Destroy(_mesh); }
    }
}
