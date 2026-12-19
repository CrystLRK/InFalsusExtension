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
        private readonly Transform _transform;
        private Vector3 _flightAxis, _flightNormal;
        private bool _hasFlight;
        private readonly Mesh _mesh;
        private Il2CppStructArray<Vector3> _vertices;
        private Il2CppStructArray<Vector3> _normals;
        private Il2CppStructArray<Vector2> _uv0, _uv1, _uv2;
        private Il2CppStructArray<Vector2> _endpointTimes;
        private Il2CppStructArray<int> _triangles;
        private ContinuousVisualPath _path;
        private int _segments, _boundary = -1;
        private bool _cached;
        // Only the plain, owned shader can reuse these writes. A style may
        // rewrite _Color.a after interpolation, even for identical source colors.
        private struct MaterialState
        {
            internal IntPtr Shader;
            internal Vector4 Range;
            internal float Start, Length;
            internal bool Head, Tail;
            internal Color Body, Center, Glow, Cap;
        }
        private MaterialState _plain;
        internal void InvalidateMaterial() => _plain = default;
        private double _cut = double.NaN, _lastWidth = double.NaN, _lastScale = double.NaN;
        private double _center, _startWidth, _endCenter, _endWidth;
        private int _leftEase, _rightEase;
        private Vector4 _endpointWindows;
        private float _groupOpacity = float.NaN;
        private bool _flat, _flatHasAlpha, _needsSigned, _flatRestorePending;
        private bool _signed, _signedLayout, _signedUnavailable, _eligible;
        private bool _disposed, _meshDetached, _restorePending, _restoreRetried;
        private SkyAreaOpacity.NativeBody _nativeOpacity;
        private bool _nativeOpacityAttempted;

        internal bool HasOpacityOutput => (_signed || _flat || _nativeOpacity != null) && !_meshDetached && !_restorePending;

        internal bool HasSubmission => _cached && !_disposed && !_meshDetached && !_restorePending;

        // Called only on inactive, privately owned decoration strips. Keep the
        // allocated buffers, never the previous chart path or shader overrides.
        internal bool TryRetire()
        {
            if (!HasSubmission || _signedUnavailable || _restoreRetried || _flatRestorePending ||
                _filter == null || _renderer == null || _material == null || _mesh == null ||
                _filter.sharedMesh != _mesh || _renderer.sharedMaterial != _material)
                return false;
            RestoreNativeOpacity();
            if (!RestoreFlat() || (_signed && !SkyColorMaterials.RestoreSigned(_material))) return false;
            _signed = _needsSigned = _eligible = _nativeOpacityAttempted = false;
            _cached = false;
            _path = null;
            _boundary = -1;
            _cut = double.NaN;
            _groupOpacity = float.NaN;
            InvalidateMaterial();
            return true;
        }

        internal OwnedSkyContinuousMesh(GameObject target, bool shadow)
        {
            _filter = target.GetComponent<MeshFilter>();
            _renderer = target.GetComponent<MeshRenderer>();
            if (_filter == null || _renderer == null || _renderer.sharedMaterial == null)
                throw new InvalidOperationException("Owned SkyArea mesh resources are unavailable");
            _shadow = shadow;
            _transform = _filter.transform;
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
            Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails colors,
            bool signedSkyEligible = false, Vector3? flightAxis = null, float groupAlpha = 1f,
            bool useGroupOpacity = false)
        {
            if (_restorePending)
            {
                if (_restoreRetried) return;
                _restoreRetried = true;
                if (_flatRestorePending)
                {
                    if (!SkyColorMaterials.RestoreOwned(_material)) return;
                    _flatRestorePending = _flat = false;
                    _groupOpacity = float.NaN;
                    _path = null;
                }
                else
                {
                    if (!SkyColorMaterials.RestoreSigned(_material)) return;
                    _signedUnavailable = true;
                }
                _restorePending = false;
                _signed = false;
            }
            Vector3 meshAxis = default;
            if (flightAxis.HasValue)
            {
                Vector3 scale = _transform.localScale;
                Vector3 rotated = Quaternion.Inverse(_transform.localRotation) * flightAxis.Value;
                meshAxis = new Vector3(rotated.x / scale.x, rotated.y / scale.y, rotated.z / scale.z);
            }
            bool flightChanged = _hasFlight != flightAxis.HasValue || !_flightAxis.Equals(meshAxis);
            if (flightChanged)
            {
                _hasFlight = flightAxis.HasValue;
                _flightAxis = meshAxis;
                Vector3 towardBack = Vector3.Cross(meshAxis, Vector3.right);
                _flightNormal = towardBack.sqrMagnitude > 1e-12f ? towardBack.normalized : Vector3.back;
            }
            bool pathChanged = !ReferenceEquals(_path, path);
            bool eligible = signedSkyEligible && !_shadow;
            bool geometryChanged = pathChanged || flightChanged ||
                _lastWidth != horizontalScale || _lastScale != zPerMs ||
                _center != center || _startWidth != startWidth || _endCenter != endCenter ||
                _endWidth != endWidth || _leftEase != leftEase || _rightEase != rightEase;
            if (geometryChanged) _cached = false;
            bool changed = geometryChanged || _cut != authoredCut;
            bool modeChanged = pathChanged || _eligible != eligible;
            _path = path;
            _center = center; _startWidth = startWidth; _endCenter = endCenter; _endWidth = endWidth;
            _leftEase = leftEase; _rightEase = rightEase;
            _eligible = eligible;
            var stage = SkyColorMaterials.SignedStage.MaterialBinding;
            try
            {
                if (modeChanged || _meshDetached) InvalidateMaterial();
                if (modeChanged)
                {
                    _needsSigned = eligible && TryGetEndpointWindows(path, out _endpointWindows);
                    bool signed = _needsSigned && !_signedUnavailable;
                    if (signed && !_signed)
                    {
                        DetachMesh();
                        RestoreNativeOpacity();
                        if (!RestoreFlat()) return;
                        signed = SkyColorMaterials.TryBindSigned(_material, out _restorePending);
                        _groupOpacity = float.NaN;
                        _signedUnavailable = !signed;
                        if (_restorePending) return;
                    }
                    if (!signed && _signed)
                    {
                        DetachMesh();
                        if (!SkyColorMaterials.RestoreSigned(_material))
                        {
                            _restorePending = true;
                            return;
                        }
                    }
                    _signed = signed;
                }
                SkyColorRuntime.Style style = default;
                bool styled = !_shadow && colors != null && SkyColorRuntime.TryGetCloneStyle(colors.Pointer, out style);
                if (eligible && !_needsSigned && styled && !style.Glow && SkyColorMaterials.Prepare())
                {
                    if (!_flat)
                    {
                        RestoreNativeOpacity();
                        InvalidateMaterial();
                        _groupOpacity = float.NaN;
                    }
                    if (!_flat || _flatHasAlpha != style.HasAlpha)
                    {
                        _flat = SkyColorMaterials.ApplyOwned(_material, style, out _flatRestorePending);
                        if (_flatRestorePending)
                        {
                            _restorePending = true;
                            DetachMesh();
                            return;
                        }
                        _flatHasAlpha = style.HasAlpha;
                    }
                }
                else if (!RestoreFlat()) return;
                if (useGroupOpacity && !_signed && !_flat && !_shadow && !_nativeOpacityAttempted)
                {
                    InvalidateMaterial();
                    _nativeOpacity = SkyAreaOpacity.TryBindNativeBody(_material);
                    _nativeOpacityAttempted = true;
                    _groupOpacity = float.NaN;
                }
                else if (!useGroupOpacity)
                    RestoreNativeOpacity();
                bool submittingSigned = _signed && !_signedLayout;
                stage = SkyColorMaterials.SignedStage.MeshLayout;
                if (changed || _meshDetached || _signedLayout != _signed)
                    Fill(authoredCut, horizontalScale, zPerMs);
                stage = SkyColorMaterials.SignedStage.MaterialParameters;
                if (!_shadow)
                    UpdateMaterial(path, zPerMs, visualNow, visualStart, materialDepthScale,
                        red, head, tail, previousRange, nextRange, colors, styled, style);
                if (_signed || _flat || _nativeOpacity != null)
                    ApplyGroupOpacity(groupAlpha);
                stage = SkyColorMaterials.SignedStage.MeshLayout;
                AttachMesh();
                if (submittingSigned)
                    SkyColorMaterials.ReportSignedSubmitted();
            }
            catch (Exception error) when (_signed)
            {
                SkyColorMaterials.ReportSignedFailure(stage, error);
                _signedUnavailable = true;
                DetachMesh();
                if (!SkyColorMaterials.RestoreSigned(_material))
                {
                    _restorePending = true;
                    return;
                }
                _signed = false;
                Fill(authoredCut, horizontalScale, zPerMs);
                UpdateMaterial(path, zPerMs, visualNow, visualStart, materialDepthScale,
                    red, head, tail, previousRange, nextRange, colors, false, default);
                AttachMesh();
            }
        }

        private void DetachMesh()
        {
            if (_meshDetached) return;
            if (_filter.sharedMesh != _mesh)
                throw new InvalidOperationException("Owned SkyArea mesh is no longer attached to its filter");
            // The caller may activate its Band after this update. Publish a mesh only
            // once the corresponding shader, layout and material parameters are ready.
            _filter.sharedMesh = null;
            _meshDetached = true;
            if (_filter.sharedMesh != null)
                throw new InvalidOperationException("Owned SkyArea mesh detachment failed");
        }

        private void AttachMesh()
        {
            if (!_meshDetached) return;
            if (_filter.sharedMesh != null)
                throw new InvalidOperationException("Owned SkyArea mesh filter acquired another mesh");
            _filter.sharedMesh = _mesh;
            if (_filter.sharedMesh != _mesh)
                throw new InvalidOperationException("Owned SkyArea mesh attachment failed");
            _meshDetached = false;
        }

        private static bool Same(in Color a, in Color b) =>
            a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        private void UpdateMaterial(ContinuousVisualPath path, double zPerMs,
            double visualNow, double visualStart, double materialDepthScale, float red,
            bool head, bool tail, Vector2 previousRange, Vector2 nextRange,
            Il2Cppifapp.Game.Scenes.Game.SafeAreaColorDetails colors, bool styled, SkyColorRuntime.Style style)
        {
            IntPtr shader = !styled && !_signed && _nativeOpacity == null && colors != null
                ? _material.shader?.Pointer ?? IntPtr.Zero : IntPtr.Zero;
            bool refresh = shader == IntPtr.Zero || _plain.Shader != shader;
            // A failed or partial submission must never mark its inputs as current.
            _plain.Shader = IntPtr.Zero;
            var range = new Vector4(previousRange.x, previousRange.y, nextRange.x, nextRange.y);
            float start = (float)(visualStart / 1000.0 * materialDepthScale);
            float length = (float)((path.Wind[path.Count - 1] - path.Wind[0]) * zPerMs);
            if (refresh || range.x != _plain.Range.x || range.y != _plain.Range.y ||
                range.z != _plain.Range.z || range.w != _plain.Range.w)
                _material.SetVector("_MissingRange", range);
            if (refresh || start != _plain.Start) _material.SetFloat("_VisualStart", start);
            if (refresh || length != _plain.Length) _material.SetFloat("_VisualLength", length);
            _material.SetFloat("_VisualChartProgress", (float)(visualNow / 1000.0 * materialDepthScale));
            if (refresh || head != _plain.Head) _material.SetFloat("_IsFirstOfGroup", head ? 1f : 0f);
            if (refresh || tail != _plain.Tail) _material.SetFloat("_IsLastOfGroup", tail ? 1f : 0f);
            if (colors != null)
            {
                float blend = red * red;
                Color body = Color.Lerp(colors.MainColorDefault, colors.MainColorRed, blend);
                if (_flat && style.HasAlpha) body.a = (style.Rgba & 255) / 255f;
                Color center = Color.Lerp(colors.EdgeCenterColorDefault, colors.EdgeCenterColorRed, blend);
                Color glow = Color.Lerp(colors.EdgeGlowColorDefault, colors.EdgeGlowColorRed, blend);
                Color cap = Color.Lerp(colors.FrontBackDefault, colors.FrontBackRed, blend);
                if (refresh || !Same(body, _plain.Body)) _material.SetColor("_Color", body);
                if (refresh || !Same(center, _plain.Center)) _material.SetColor("_EdgeCenterColor", center);
                if (refresh || !Same(glow, _plain.Glow)) _material.SetColor("_EdgeGlowColor", glow);
                if (refresh || !Same(cap, _plain.Cap)) _material.SetColor("_FrontBackColor", cap);
                _plain.Body = body; _plain.Center = center; _plain.Glow = glow; _plain.Cap = cap;
            }
            if (_signed)
            {
                _material.SetVector("_IFEndpointWindows", _endpointWindows);
                SkyColorMaterials.ApplySignedStyle(_material, styled, style);
            }
            _plain.Range = range;
            _plain.Start = start;
            _plain.Length = length;
            _plain.Head = head;
            _plain.Tail = tail;
            _plain.Shader = shader;
        }

        internal void RestoreGroupOpacity()
        {
            if (HasOpacityOutput)
                ApplyGroupOpacity(1f);
        }

        private bool RestoreFlat()
        {
            if (!_flat && !_flatRestorePending) return true;
            if (!SkyColorMaterials.RestoreOwned(_material))
            {
                _restorePending = _flatRestorePending = true;
                if (!_disposed) DetachMesh();
                return false;
            }
            _flat = false;
            _groupOpacity = float.NaN;
            InvalidateMaterial();
            return true;
        }

        private void RestoreNativeOpacity()
        {
            if (_nativeOpacity == null) return;
            InvalidateMaterial();
            _nativeOpacity.Restore();
            _nativeOpacity = null;
            _nativeOpacityAttempted = false;
        }

        private void ApplyGroupOpacity(float opacity)
        {
            if (_groupOpacity == opacity)
                return;
            _material.SetFloat(SkyAreaOpacity.BodyProperty, opacity);
            _groupOpacity = opacity;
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
            if (_signed && (_endpointTimes == null || _endpointTimes.Length != _vertices.Length))
                _endpointTimes = new Il2CppStructArray<Vector2>(_vertices.Length);
            // Only the cut segment differs from absolute authored rows. Restore
            // the old boundary even on forward seeks, ready for any rewind.
            bool rebuild = !_cached || _signedLayout != _signed || _meshDetached;
            _cached = false;
            int boundary = Math.Clamp(_path.FirstRowAfter(first) - 1, 0, segments);
            // The visible index slice changes at a boundary. Within the same
            // slice only the cut segment can change its winding on a reverse leg.
            bool submitIndices = rebuild || _boundary != boundary;
            if (rebuild)
            {
                for (int i = 0; i < segments; ++i)
                    WriteSegment(i, i == boundary ? first : _path.Times[i], horizontalScale, zPerMs);
                _mesh.Clear(_signedLayout == _signed);
            }
            else
            {
                if (_boundary != boundary && _boundary >= 0 && _boundary < segments)
                    WriteSegment(_boundary, _path.Times[_boundary], horizontalScale, zPerMs);
                if (boundary < segments)
                {
                    int winding = _triangles[boundary * 6 + 1];
                    WriteSegment(boundary, first, horizontalScale, zPerMs);
                    submitIndices |= winding != _triangles[boundary * 6 + 1];
                }
            }
            if (segments > 0)
            {
                _mesh.vertices = _vertices;
                if (rebuild) _mesh.normals = _normals;
                _mesh.uv = _uv0;
                _mesh.uv2 = _uv1;
                _mesh.uv3 = _uv2;
                if (_signed) _mesh.uv4 = _endpointTimes;
                if (submitIndices)
                    _mesh.SetTriangles(_triangles, boundary * 6, (segments - boundary) * 6, 0, false, 0);
                _mesh.RecalculateBounds();
            }
            _boundary = boundary;
            _signedLayout = _signed;
            _cached = true;
            _cut = cut; _lastWidth = horizontalScale; _lastScale = zPerMs;
        }

        private void WriteSegment(int i, double previous, float horizontalScale, double zPerMs)
        {
            double end = _path.Times[i + 1];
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

        private void WriteRow(int vertex, double time, float scale, double zPerMs, bool right)
        {
            double u = _path.ProgressAt(time);
            double leftStart = -_startWidth * 0.5;
            double rightStart = _startWidth * 0.5;
            double leftEnd = _endCenter - _center - _endWidth * 0.5;
            double rightEnd = _endCenter - _center + _endWidth * 0.5;
            double left = leftStart + (leftEnd - leftStart) * Ease(_leftEase, u);
            double rightValue = rightStart + (rightEnd - rightStart) * Ease(_rightEase, u);
            double wind = _path.WindAt(time);
            float z = (float)((wind - _path.Wind[0]) * zPerMs);
            float x = (float)((right ? rightValue : left) * scale);
            _vertices[vertex] = _hasFlight
                ? new Vector3(x + _flightAxis.x * z, _flightAxis.y * z, _flightAxis.z * z)
                : new Vector3(x, z, 0f);
            _normals[vertex] = _hasFlight ? _flightNormal : Vector3.back;
            // Native three UV channels: absolute vertex X & authored progress;
            // side & signed depth; current width & total longitudinal span.
            _uv0[vertex] = new Vector2((float)((right ? rightValue : left) + _center), (float)u);
            _uv1[vertex] = new Vector2(right ? 1f : 0f, z);
            double endWind = _path.Wind[_path.Count - 1];
            _uv2[vertex] = new Vector2((float)(rightValue - left),
                _signed ? (float)Math.Abs((endWind - wind) * zPerMs)
                        : (float)((endWind - _path.Wind[0]) * zPerMs));
            if (_signed)
                _endpointTimes[vertex] = new Vector2((float)(time - _path.StartMs),
                    (float)(_path.EndMs - time));
        }

        internal static bool TryGetEndpointWindows(ContinuousVisualPath path, out Vector4 windows)
        {
            const double tolerance = 1e-9;
            windows = default;
            double start = path.StartMs, end = path.EndMs;
            if (start >= end) return false;

            double first = end, last = start;
            double startWind = path.Wind[0], endWind = path.Wind[path.Count - 1];
            bool negative = false, stationaryHead = false, stationaryTail = false;
            int previousDirection = 0;
            for (int i = 1; i < path.Count; i++)
            {
                double before = path.Wind[i - 1], after = path.Wind[i];
                double delta = after - before;
                double from = path.Times[i - 1], to = path.Times[i];
                negative |= delta < 0;
                int direction = Math.Abs(delta) <= tolerance ? 0 : Math.Sign(delta);
                if (i == 1) stationaryHead = direction == 0;
                if (i == path.Count - 1) stationaryTail = direction == 0;
                if (i > 1 && direction != previousDirection) Protect(from);
                previousDirection = direction;
                ProtectCrossing(startWind, before, after, from, to);
                if (endWind != startWind)
                    ProtectCrossing(endWind, before, after, from, to);
            }

            if (!negative) return false;
            windows = new Vector4(stationaryHead ? 0f : (float)((first - start) * 0.5),
                stationaryTail ? 0f : (float)((end - last) * 0.5),
                stationaryHead ? 1f : 0f, stationaryTail ? 1f : 0f);
            return true;

            void Protect(double time)
            {
                if (!(start < time && time < end)) return;
                first = Math.Min(first, time);
                last = Math.Max(last, time);
            }

            void ProtectCrossing(double level, double before, double after, double from, double to)
            {
                double left = before - level, right = after - level;
                if (Math.Abs(left) <= tolerance) Protect(from);
                if (Math.Abs(right) <= tolerance) Protect(to);
                if ((left < 0 && right > 0) || (left > 0 && right < 0))
                    Protect(from + (to - from) * (left / (left - right)));
            }
        }

        private static double Ease(int ease, double u) => ease switch
        {
            1 => Math.Sin(u * Math.PI * 0.5),
            2 => 1.0 - Math.Cos(u * Math.PI * 0.5),
            _ => u,
        };

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_filter != null && _filter.sharedMesh == _mesh) _filter.sharedMesh = null;
            if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
            if (!_shadow)
            {
                RestoreNativeOpacity();
                if (_signed || (_restorePending && !_flatRestorePending)) SkyColorMaterials.RestoreSigned(_material);
                else if (!RestoreFlat()) return;
            }
            _endpointTimes = null;
            _path = null;
        }
    }
}
