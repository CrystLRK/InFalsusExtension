using System;
using System.Collections.Generic;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Owned v5 skin on the verified Flick backing plane; no native resource edits.</summary>
    internal sealed class SkynoteFlickSkin : IDisposable
    {
        internal GameObject Object { get; private set; }
        private GameObject _backing;
        private Vector3 _backingPosition;
        private Vector3 _visibleCenter;
        private MeshFilter _filter;
        private SharedMesh _held;
        private MeshKey _key;
        private sealed class SharedMesh { internal Mesh Mesh; internal int References; }
        private readonly struct MeshKey : IEquatable<MeshKey>
        {
            internal readonly float Left, Right, Bottom, Top, Z;
            internal readonly double ReferenceHeight;
            internal MeshKey(float l, float r, float b, float t, float z, double referenceHeight) { Left = l; Right = r; Bottom = b; Top = t; Z = z; ReferenceHeight = referenceHeight; }
            public bool Equals(MeshKey k) => Left == k.Left && Right == k.Right && Bottom == k.Bottom && Top == k.Top && Z == k.Z && ReferenceHeight == k.ReferenceHeight;
            public override bool Equals(object obj) => obj is MeshKey key && Equals(key);
            public override int GetHashCode() => HashCode.Combine(Left, Right, Bottom, Top, Z, ReferenceHeight);
        }
        private static readonly Dictionary<MeshKey, SharedMesh> Meshes = new();
        private Material _material;
        private MeshRenderer _renderer;
        internal Bounds Bounds => _renderer.bounds;
        private float _right2, _right3, _left0, _left1, _bottom, _top, _z, _span, _width = float.NaN;
        private static readonly int Tint = Shader.PropertyToID("_Color");

        internal SkynoteFlickSkin(GameObject prefab, Transform parent)
        {
            try
            {
                var source = prefab?.GetComponent<IFCEFlickNoteV3>();
                if (source == null || source.backingMesh == null || source.backingMeshRenderer == null)
                    throw new InvalidOperationException("Skynote Flick template is unavailable");
                Transform original = prefab.transform;
                Transform backing = source.backingMesh.transform;
                if (backing.parent != original)
                    throw new InvalidOperationException("Unknown Skynote Flick template hierarchy");
                Mesh template = source.backingMesh.sharedMesh;
                Material originalMaterial = source.backingMeshRenderer.sharedMaterial;
                if (template == null || originalMaterial == null)
                    throw new InvalidOperationException("Unknown Skynote Flick template");
                var vertices = template.vertices;
                if (vertices == null || vertices.Length != 4)
                    throw new InvalidOperationException("Unknown Skynote Flick backing mesh");
                _left0 = vertices[0].x; _left1 = vertices[1].x;
                _right2 = vertices[2].x; _right3 = vertices[3].x;
                _bottom = _top = vertices[0].y; _z = vertices[0].z;
                for (int i = 0; i < vertices.Length; i++)
                {
                    _bottom = Math.Min(_bottom, vertices[i].y); _top = Math.Max(_top, vertices[i].y);
                    if (!float.IsFinite(vertices[i].x) || !float.IsFinite(vertices[i].y) ||
                        !float.IsFinite(vertices[i].z) || Math.Abs(vertices[i].z - _z) > .00001f)
                        throw new InvalidOperationException("Unknown Skynote Flick backing plane");
                }
                _span = Math.Abs(_right2 - _left1);
                if (_span <= 0 || _top <= _bottom)
                    throw new InvalidOperationException("Invalid Skynote Flick dimensions");
                Object = new GameObject("IFCE_SkynoteFlickSkin") { layer = prefab.layer };
                if (parent != null) Object.transform.SetParent(parent, false);
                Object.transform.localRotation = original.localRotation;
                Object.transform.localScale = original.localScale;
                _backing = new GameObject("MeiTriangleSkin") { layer = prefab.layer };
                _backing.transform.SetParent(Object.transform, false);
                _backingPosition = backing.localPosition;
                _backing.transform.localPosition = _backingPosition;
                _backing.transform.localRotation = backing.localRotation;
                _backing.transform.localScale = backing.localScale;
                _filter = _backing.AddComponent<MeshFilter>();
                // Native Flick textures are channel masks; this owned mesh uses ordinary vertex colors.
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) throw new InvalidOperationException("Skynote sprite shader is unavailable");
                _material = new Material(shader) { name = "IFCE_SkynoteMeiMaterial", renderQueue = originalMaterial.renderQueue };
                if (!_material.HasProperty(Tint)) throw new InvalidOperationException("Unknown Skynote sprite tint contract");
                _material.mainTexture = Texture2D.whiteTexture;
                var renderer = _backing.AddComponent<MeshRenderer>();
                _renderer = renderer;
                renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                Object.SetActive(false);
            }
            catch { Dispose(); throw; }
        }

        internal void Update(float width, float alpha)
        {
            if (!float.IsFinite(width) || width <= 0 || !float.IsFinite(alpha))
                throw new InvalidOperationException("Invalid Skynote visual dimensions or opacity");
            if (_width != width)
            {
                // Complete native width endpoint calculation, then fill its rectangular visible bounds.
                float right2 = _right2 + (1f - width) * _span;
                float right3 = _right3 + (1f - width) * _span;
                float left = Math.Min(Math.Min(_left0, _left1), Math.Min(right2, right3));
                float right = Math.Max(Math.Max(_left0, _left1), Math.Max(right2, right3));
                float centerY = (_bottom + _top) * .5f;
                float halfHeight = (_top - _bottom) * .45f;
                var key = new MeshKey(left, right, centerY - halfHeight, centerY + halfHeight, _z, (double)_top - _bottom);
                if (!Meshes.TryGetValue(key, out var next))
                {
                    next = new SharedMesh { Mesh = BuildMesh(key) };
                    Meshes.Add(key, next);
                }
                next.References++;
                var previous = _held; var previousKey = _key;
                try { _filter.sharedMesh = next.Mesh; }
                catch { ReleaseMesh(key, next); throw; }
                _held = next; _key = key;
                ReleaseMesh(previousKey, previous);
                // Normalize the complete visible rectangle to the note root.
                // A zero center remains zero through the root's rotation and
                // scale, for both planar and height-authored Skynotes.
                Transform root = Object.transform;
                Vector3 center = _backingPosition + _backing.transform.localRotation *
                    Vector3.Scale(_backing.transform.localScale,
                        new Vector3((left + right) * .5f, (_bottom + _top) * .5f, _z));
                Vector3 scale = root.localScale;
                if (scale.x == 0 || scale.y == 0 || scale.z == 0)
                    throw new InvalidOperationException("Invalid Skynote template scale");
                _backing.transform.localPosition = _backingPosition - center;
                _visibleCenter = new Vector3((left + right) * .5f, centerY, _z);
                _width = width;
            }
            _material.SetColor(Tint, new Color(1, 1, 1, Mathf.Clamp01(alpha)));
        }

        internal bool TryPresentedPose(Transform parent, out SkynotePresentedPose pose)
        {
            pose = default;
            if (Object == null || _backing == null || _held == null || parent == null) return false;
            Transform root = Object.transform, backing = _backing.transform;
            if (root.parent == null || root.parent.Pointer != parent.Pointer) return false;
            Quaternion rootRotation = root.localRotation, backingRotation = backing.localRotation;
            Vector3 rootScale = root.localScale, backingScale = backing.localScale;
            // Read the completed owned instance, including its actual center normalization.
            Vector3 inRoot = backing.localPosition + backingRotation * Vector3.Scale(backingScale, _visibleCenter);
            pose = new SkynotePresentedPose {
                Center = root.localPosition + rootRotation * Vector3.Scale(rootScale, inRoot),
                RootRotation = rootRotation, RootScale = rootScale,
                BackingRotation = backingRotation, BackingScale = backingScale,
                Height = _key.Top - _key.Bottom };
            return pose.IsValid;
        }

        private static Mesh BuildMesh(MeshKey key)
        {
                var geometry = SkynoteSkinGeometry.Build(key.Left, key.Right, key.Bottom, key.Top, key.Z, key.ReferenceHeight);
                var vertices = new Vector3[geometry.Vertices.Count];
                var colors = new Color[vertices.Length];
                var uv = new Vector2[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    var point = geometry.Vertices[i];
                    vertices[i] = new Vector3((float)point.X, (float)point.Y, (float)point.Z);
                    colors[i] = new Color(((point.Rgb >> 16) & 255) / 255f,
                        ((point.Rgb >> 8) & 255) / 255f, (point.Rgb & 255) / 255f, 1f);
                }
                var mesh = new Mesh { name = "IFCE_SkynoteMeiMesh" };
                try
                {
                    mesh.vertices = vertices; mesh.colors = colors; mesh.uv = uv;
                    mesh.triangles = geometry.Indices.ToArray(); mesh.RecalculateBounds(); return mesh;
                }
                catch { UnityEngine.Object.Destroy(mesh); throw; }
        }
        private static void ReleaseMesh(MeshKey key, SharedMesh held)
        {
            if (held == null || --held.References != 0) return;
            Meshes.Remove(key); UnityEngine.Object.Destroy(held.Mesh);
        }

        internal bool IsAlive => Object != null && _backing != null && _filter != null &&
            _renderer != null && _material != null;

        public void Dispose()
        {
            Exception failure = null;
            try
            {
                try { if (Object != null) Object.SetActive(false); }
                catch (Exception error) { failure = error; }
                try { if (Object != null) UnityEngine.Object.Destroy(Object); }
                catch (Exception error) { failure ??= error; }
                try { ReleaseMesh(_key, _held); }
                catch (Exception error) { failure ??= error; }
                try { if (_material != null) UnityEngine.Object.Destroy(_material); }
                catch (Exception error) { failure ??= error; }
            }
            finally
            {
                _held = null;
                Object = null; _filter = null; _material = null; _backing = null; _renderer = null;
            }
            if (failure != null)
                throw new InvalidOperationException("Skynote owned skin cleanup failed", failure);
        }
    }
}
