using System;
using UnityEngine;

namespace InFalsusChartExt
{
    internal struct HoldMeshVertex
    {
        internal Vector3 Position, Normal;
        internal Vector2 Uv;
        internal static HoldMeshVertex Lerp(HoldMeshVertex a, HoldMeshVertex b, float u) => new HoldMeshVertex
        {
            Position = new Vector3(a.Position.x + (b.Position.x - a.Position.x) * u, a.Position.y + (b.Position.y - a.Position.y) * u, a.Position.z + (b.Position.z - a.Position.z) * u),
            Normal = new Vector3(a.Normal.x + (b.Normal.x - a.Normal.x) * u, a.Normal.y + (b.Normal.y - a.Normal.y) * u, a.Normal.z + (b.Normal.z - a.Normal.z) * u),
            Uv = new Vector2(a.Uv.x + (b.Uv.x - a.Uv.x) * u, a.Uv.y + (b.Uv.y - a.Uv.y) * u)
        };
    }
    /// <summary>Preserve actual source triangles/UVs, split at signed reversals.</summary>
    internal sealed class HoldTriangleGeometry
    {
        private readonly HoldMeshVertex[] _source;
        private readonly int[] _indices;
        private readonly HoldMeshVertex[] _a = new HoldMeshVertex[8], _b = new HoldMeshVertex[8];
        internal readonly HoldMeshVertex[] Output;
        internal int Count { get; private set; }
        internal Vector3 Minimum, Maximum;
        internal HoldTriangleGeometry(HoldMeshVertex[] source, int[] indices, int slabs)
        {
            if (indices.Length % 3 != 0 || source.Length == 0 || slabs < 1) throw new ArgumentException("Invalid Hold source topology");
            for (int i = 0; i < indices.Length; i++) if (indices[i] < 0 || indices[i] >= source.Length) throw new ArgumentException("Invalid Hold vertex index");
            int capacity = checked(indices.Length / 3 * slabs * 9);
            if (capacity > 1000000) throw new ArgumentException("Owned Hold geometry exceeds its vertex budget");
            _source = source; _indices = indices; Output = new HoldMeshVertex[capacity];
        }
        internal void Fill(CopiedHoldLayout.Segment segment, SignedHoldVisualPath path, double scale, bool back, float repeat, float consumed, Vector3 flightDelta = default)
        {
            Count = 0;
            Minimum = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            Maximum = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
            if (!segment.Enabled || segment.Width == 0 || segment.Scale == 0) return;
            double factor = Math.Abs(scale);
            bool stationaryHead = path.Length <= 1e-12 || factor <= 1e-20;
            if (stationaryHead)
                flightDelta = default;
            float depthScale = 1f + flightDelta.z;
            for (int triangle = 0; triangle < _indices.Length; triangle += 3)
            {
                HoldMeshVertex v0 = Prepare(_source[_indices[triangle]], segment, back, repeat, consumed);
                HoldMeshVertex v1 = Prepare(_source[_indices[triangle + 1]], segment, back, repeat, consumed);
                HoldMeshVertex v2 = Prepare(_source[_indices[triangle + 2]], segment, back, repeat, consumed);
                float minimum = Math.Min(v0.Position.z, Math.Min(v1.Position.z, v2.Position.z));
                float maximum = Math.Max(v0.Position.z, Math.Max(v1.Position.z, v2.Position.z));
                int slabs = stationaryHead ? 1 : path.Directions.Length;
                for (int slab = 0; slab < slabs; slab++)
                {
                    float lower = slab == 0 ? float.NegativeInfinity : (float)(path.Bends[slab - 1] * factor);
                    float upper = slab == slabs - 1 ? float.PositiveInfinity : (float)(path.Bends[slab] * factor);
                    if (maximum < lower || minimum > upper || minimum == maximum && minimum == upper) continue;
                    _a[0] = v0; _a[1] = v1; _a[2] = v2;
                    int count = Clip(_a, 3, _b, lower, true);
                    count = Clip(_b, count, _a, upper, false);
                    if (count < 3) continue;
                    int sign = stationaryHead ? 1 : path.Directions[slab] * (scale < 0 ? -1 : 1);
                    bool forward = (sign > 0) == (depthScale >= 0f);
                    for (int i = 1; i < count - 1; i++)
                    {
                        Emit(_a[0], path, scale, sign, flightDelta, depthScale);
                        Emit(_a[forward ? i : i + 1], path, scale, sign, flightDelta, depthScale);
                        Emit(_a[forward ? i + 1 : i], path, scale, sign, flightDelta, depthScale);
                    }
                }
            }
        }
        private static HoldMeshVertex Prepare(HoldMeshVertex vertex, CopiedHoldLayout.Segment segment, bool back, float repeat, float consumed)
        {
            vertex.Position = new Vector3(vertex.Position.x * segment.Width, vertex.Position.y, segment.Position + vertex.Position.z * segment.Scale);
            vertex.Normal = new Vector3(vertex.Normal.x / segment.Width, vertex.Normal.y, vertex.Normal.z / segment.Scale);
            if (back) vertex.Uv.y = vertex.Uv.y > .5f ? repeat : consumed;
            return vertex;
        }
        private static int Clip(HoldMeshVertex[] input, int count, HoldMeshVertex[] output, float plane, bool greater)
        {
            if (count == 0) return 0;
            int written = 0; HoldMeshVertex previous = input[count - 1];
            void Append(HoldMeshVertex value)
            {
                if (written > 0 && SamePosition(output[written - 1], value)) return;
                output[written++] = value;
            }
            bool previousInside = greater ? previous.Position.z >= plane : previous.Position.z <= plane;
            for (int i = 0; i < count; i++)
            {
                HoldMeshVertex current = input[i]; bool inside = greater ? current.Position.z >= plane : current.Position.z <= plane;
                if (inside != previousInside)
                {
                    float u = (plane - previous.Position.z) / (current.Position.z - previous.Position.z);
                    HoldMeshVertex intersection = u == 0 ? previous : u == 1 ? current : HoldMeshVertex.Lerp(previous, current, u);
                    intersection.Position.z = plane;
                    Append(intersection);
                }
                if (inside) Append(current);
                previous = current; previousInside = inside;
            }
            if (written > 1 && SamePosition(output[0], output[written - 1])) written--;
            return written;
        }
        private static bool SamePosition(HoldMeshVertex a, HoldMeshVertex b) => a.Position.x == b.Position.x && a.Position.y == b.Position.y && a.Position.z == b.Position.z;
        private void Emit(HoldMeshVertex vertex, SignedHoldVisualPath path, double scale,
            int sign, Vector3 flightDelta, float depthScale)
        {
            vertex.Position.z = (float)path.WarpDistance(vertex.Position.z, scale);
            vertex.Normal.z *= sign;
            if (!flightDelta.Equals(default(Vector3)))
            {
                float z = vertex.Position.z;
                vertex.Position.x += flightDelta.x * z;
                vertex.Position.y += flightDelta.y * z;
                vertex.Position.z = depthScale * z;
                // Cofactor of a shear that only replaces the longitudinal basis.
                // Flip it with the winding when the transformed basis reverses.
                Vector3 n = vertex.Normal;
                float orientation = depthScale < 0f ? -1f : 1f;
                vertex.Normal = new Vector3(
                    orientation * depthScale * n.x, orientation * depthScale * n.y,
                    orientation * (n.z - flightDelta.x * n.x - flightDelta.y * n.y));
            }
            float normalLength = (float)Math.Sqrt(vertex.Normal.x * vertex.Normal.x + vertex.Normal.y * vertex.Normal.y + vertex.Normal.z * vertex.Normal.z);
            if (normalLength > 1e-12f) vertex.Normal = new Vector3(vertex.Normal.x / normalLength, vertex.Normal.y / normalLength, vertex.Normal.z / normalLength);
            if (!float.IsFinite(vertex.Position.x) || !float.IsFinite(vertex.Position.y) || !float.IsFinite(vertex.Position.z)) throw new InvalidOperationException("Non-finite owned Hold vertex");
            Output[Count++] = vertex;
            Minimum.x = Math.Min(Minimum.x, vertex.Position.x); Minimum.y = Math.Min(Minimum.y, vertex.Position.y); Minimum.z = Math.Min(Minimum.z, vertex.Position.z);
            Maximum.x = Math.Max(Maximum.x, vertex.Position.x); Maximum.y = Math.Max(Maximum.y, vertex.Position.y); Maximum.z = Math.Max(Maximum.z, vertex.Position.z);
        }
    }
}
