using System;
using UnityEngine;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace InFalsusChartExt
{
    /// <summary>
    /// Target-only copy of SkySafeArea's material/cache and _lA._aB strip
    /// stages. Each segment keeps native UV channels and authored easing;
    /// only its longitudinal coordinates consume the full signed W curve.
    /// </summary>
    internal sealed class OwnedSkyContinuousMesh : IDisposable
    {
        private readonly MeshFilter _filter;
        private readonly MeshRenderer _renderer;
        private readonly bool _shadow;
        private readonly Material _material;
        private readonly Mesh _mesh;
        private Il2CppStructArray<Vector3> _vertices;
        private Il2CppStructArray<Vector3> _normals;
        private Il2CppStructArray<Vector2> _uv0, _uv1, _uv2;
        private Il2CppStructArray<int> _triangles;
        private ContinuousVisualPath _path;
        private int _segments;
        private double _cut = double.NaN, _lastWidth = double.NaN, _lastScale = double.NaN;
        private double _center, _startWidth, _endCenter, _endWidth;
        private int _leftEase, _rightEase;

        internal OwnedSkyContinuousMesh(GameObject target, bool shadow)
        {
            _filter = target.GetComponent<MeshFilter>();
            _renderer = target.GetComponent<MeshRenderer>();
            if (_filter == null || _renderer == null || _renderer.sharedMaterial == null)
                throw new InvalidOperationException("Owned SkyArea mesh resources are unavailable");
            _shadow = shadow;
            // The caller already cloned every target material; this handle
            // neither mutates nor owns the prefab's shared asset.
            _material = _renderer.sharedMaterial;
            _mesh = new Mesh { name = "IFCE_AuthoredSkyStrip" };
            _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _mesh.MarkDynamic();
            _filter.sharedMesh = _mesh;
        }

        internal void Update(ContinuousVisualPath path, double authoredCut, double center,
            double startWidth, double endCenter, double endWidth, int leftEase, int rightEase,
            float horizontalScale, double zPerMs, double visualNow, double visualStart,
            double materialDepthScale, float red, bool head, bool tail,
            Vector2 previousRange, Vector2 nextRange,
            Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails colors)
        {
            bool changed = !ReferenceEquals(_path, path) || _cut != authoredCut ||
                _lastWidth != horizontalScale || _lastScale != zPerMs ||
                _center != center || _startWidth != startWidth || _endCenter != endCenter ||
                _endWidth != endWidth || _leftEase != leftEase || _rightEase != rightEase;
            _path = path;
            _center = center; _startWidth = startWidth; _endCenter = endCenter; _endWidth = endWidth;
            _leftEase = leftEase; _rightEase = rightEase;
            if (changed) Fill(authoredCut, horizontalScale, zPerMs);
            if (_shadow) return;
            _material.SetVector("_MissingRange", new Vector4(previousRange.x, previousRange.y, nextRange.x, nextRange.y));
            _material.SetFloat("_VisualStart", (float)(visualStart / 1000.0 * materialDepthScale));
            _material.SetFloat("_VisualLength", (float)((path.Wind[path.Count - 1] - path.Wind[0]) * zPerMs));
            _material.SetFloat("_VisualChartProgress", (float)(visualNow / 1000.0 * materialDepthScale));
            _material.SetFloat("_IsFirstOfGroup", head ? 1f : 0f);
            _material.SetFloat("_IsLastOfGroup", tail ? 1f : 0f);
            if (colors != null)
            {
                float blend = red * red;
                _material.SetColor("_Color", Color.Lerp(colors.MainColorDefault, colors.MainColorRed, blend));
                _material.SetColor("_EdgeCenterColor", Color.Lerp(colors.EdgeCenterColorDefault, colors.EdgeCenterColorRed, blend));
                _material.SetColor("_EdgeGlowColor", Color.Lerp(colors.EdgeGlowColorDefault, colors.EdgeGlowColorRed, blend));
                _material.SetColor("_FrontBackColor", Color.Lerp(colors.FrontBackDefault, colors.FrontBackRed, blend));
            }
            if (colors != null && SkyColorRuntime.TryGetCloneStyle(colors.Pointer, out uint rgba, out bool glow))
                SkyColorMaterials.ApplyOwned(_material, rgba, glow);
            else SkyColorMaterials.RestoreOwned(_material);
        }

        private void Fill(double cut, float horizontalScale, double zPerMs)
        {
            double first = Math.Clamp(cut, _path.StartMs, _path.EndMs);
            int segments = _path.Count - 1;
            if (_vertices == null || _segments != segments)
            {
                _segments = segments;
                int vertices = segments * 4;
                _vertices = new Il2CppStructArray<Vector3>(vertices);
                _normals = new Il2CppStructArray<Vector3>(vertices);
                _uv0 = new Il2CppStructArray<Vector2>(vertices);
                _uv1 = new Il2CppStructArray<Vector2>(vertices);
                _uv2 = new Il2CppStructArray<Vector2>(vertices);
                _triangles = new Il2CppStructArray<int>(segments * 6);
                for (int i = 0; i < segments; i++)
                {
                    int b = i * 4, t = i * 6;
                    // Native triangles (0,1,3) and (3,1,2).
                    _triangles[t] = b; _triangles[t + 1] = b + 1; _triangles[t + 2] = b + 3;
                    _triangles[t + 3] = b + 3; _triangles[t + 4] = b + 1; _triangles[t + 5] = b + 2;
                }
            }
            for (int i = 0; i < segments; i++)
            {
                // Spent segments become degenerate at the exact authored cut;
                // fixed-capacity buffers survive every frame and pool reuse.
                double previous = Math.Max(first, _path.Times[i]);
                double end = Math.Max(first, _path.Times[i + 1]);
                WriteRow(i * 4, previous, horizontalScale, zPerMs, false);
                WriteRow(i * 4 + 1, end, horizontalScale, zPerMs, false);
                WriteRow(i * 4 + 2, end, horizontalScale, zPerMs, true);
                WriteRow(i * 4 + 3, previous, horizontalScale, zPerMs, true);
                // Preserve front-facing winding for each reverse leg, as the
                // former independent mirrored strip did for a whole span.
                int b = i * 4, ti = i * 6;
                bool reverse = _path.WindAt(end) < _path.WindAt(previous);
                _triangles[ti] = b;
                _triangles[ti + 1] = b + (reverse ? 3 : 1);
                _triangles[ti + 2] = b + (reverse ? 1 : 3);
                _triangles[ti + 3] = b + 3;
                _triangles[ti + 4] = b + (reverse ? 2 : 1);
                _triangles[ti + 5] = b + (reverse ? 1 : 2);
            }
            _mesh.Clear();
            if (segments > 0)
            {
                _mesh.vertices = _vertices;
                _mesh.normals = _normals;
                _mesh.uv = _uv0;
                _mesh.uv2 = _uv1;
                _mesh.uv3 = _uv2;
                _mesh.triangles = _triangles;
                _mesh.RecalculateBounds();
            }
            _cut = cut; _lastWidth = horizontalScale; _lastScale = zPerMs;
        }

        private void WriteRow(int vertex, double time, float scale, double zPerMs, bool right)
        {
            double u = _path.ProgressAt(time);
            double leftStart = -_startWidth * 0.5;
            double rightStart = _startWidth * 0.5;
            double leftEnd = _endCenter - _center - _endWidth * 0.5;
            double rightEnd = _endCenter - _center + _endWidth * 0.5;
            double left = leftStart + (leftEnd - leftStart) * Ease(_leftEase, u);
            double rightValue = rightStart + (rightEnd - rightStart) * Ease(_rightEase, u);
            float z = (float)((_path.WindAt(time) - _path.Wind[0]) * zPerMs);
            _vertices[vertex] = new Vector3((float)((right ? rightValue : left) * scale), z, 0f);
            _normals[vertex] = Vector3.back;
            // Native three UV channels: absolute vertex X & authored progress;
            // side & signed depth; current width & total longitudinal span.
            _uv0[vertex] = new Vector2((float)((right ? rightValue : left) + _center), (float)u);
            _uv1[vertex] = new Vector2(right ? 1f : 0f, z);
            _uv2[vertex] = new Vector2((float)(rightValue - left),
                (float)((_path.Wind[_path.Count - 1] - _path.Wind[0]) * zPerMs));
        }

        private static double Ease(int ease, double u) => ease switch
        {
            1 => Math.Sin(u * Math.PI * 0.5),
            2 => 1.0 - Math.Cos(u * Math.PI * 0.5),
            _ => u,
        };

        public void Dispose()
        {
            if (_filter != null && _filter.sharedMesh == _mesh) _filter.sharedMesh = null;
            if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
            if (!_shadow) SkyColorMaterials.RestoreOwned(_material);
            _path = null;
        }
    }
}
