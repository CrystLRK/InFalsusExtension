using System;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Independent copy of Flick _n/_N mesh, texture and opacity preparation.</summary>
    internal sealed class SkynoteFlickSkin : IDisposable
    {
        internal GameObject Object { get; private set; }
        private GameObject _backing, _marker;
        private Mesh _mesh, _markerMesh;
        private Material _material, _markerMaterial;
        private Texture _short, _long;
        private Vector3[] _vertices;
        private float _right2, _right3, _span, _width = float.NaN;
        private static readonly int Base = Shader.PropertyToID("_Base");
        private static readonly int Scale = Shader.PropertyToID("_Scale");
        private static readonly int Opacity = Shader.PropertyToID("_Opacity");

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
                Material material = source.backingMeshRenderer.sharedMaterial;
                if (template == null || material == null || !material.HasProperty(Base) ||
                    !material.HasProperty(Scale) || !material.HasProperty(Opacity))
                    throw new InvalidOperationException("Unknown Skynote Flick material contract");
                _short = source.shortDefaultBackingTexture;
                _long = source.longDefaultBackingTexture;
                if (_short == null || _long == null)
                    throw new InvalidOperationException("Skynote Flick width textures are unavailable");
                Object = new GameObject("IFCE_SkynoteFlickSkin") { layer = prefab.layer };
                if (parent != null) Object.transform.SetParent(parent, false);
                Object.transform.localRotation = original.localRotation;
                Object.transform.localScale = original.localScale;
                _backing = new GameObject("Backing") { layer = prefab.layer };
                _backing.transform.SetParent(Object.transform, false);
                _backing.transform.localPosition = backing.localPosition;
                _backing.transform.localRotation = backing.localRotation;
                _backing.transform.localScale = backing.localScale;
                _mesh = UnityEngine.Object.Instantiate(template);
                _mesh.name = "IFCE_SkynoteFlickMesh";
                var native = _mesh.vertices;
                if (native == null || native.Length != 4)
                    throw new InvalidOperationException("Unknown Skynote Flick backing mesh");
                _vertices = new Vector3[native.Length];
                for (int i = 0; i < native.Length; i++) _vertices[i] = native[i];
                _right2 = _vertices[2].x; _right3 = _vertices[3].x;
                _span = Math.Abs(_vertices[2].x - _vertices[1].x);
                if (!float.IsFinite(_span) || _span <= 0)
                    throw new InvalidOperationException("Invalid Skynote Flick backing span");
                _backing.AddComponent<MeshFilter>().sharedMesh = _mesh;
                var renderer = _backing.AddComponent<MeshRenderer>();
                _material = new Material(material) { name = "IFCE_SkynoteFlickMaterial" };
                renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                // The original textures are shader-channel masks, not ordinary
                // sprite colors. Keep their UV/mask data exact; the independent
                // cyan/white neutral click marker replaces the directional layer.
                _marker = new GameObject("NeutralClick") { layer = prefab.layer };
                _marker.transform.SetParent(Object.transform, false);
                _markerMesh = new Mesh { name = "IFCE_SkynoteClickMesh" };
                _markerMesh.vertices = new Vector3[] { new(-.5f,0,0),new(0,.5f,0),new(.5f,0,0),new(0,-.5f,0),new(0,0,-.001f) };
                _markerMesh.triangles = new[] { 0,1,4,1,2,4,2,3,4,3,0,4 };
                _markerMesh.colors = new[] { new Color(.15f,.9f,1f,1f),Color.white,new Color(.15f,.9f,1f,1f),Color.white,Color.white };
                _markerMesh.RecalculateBounds();
                _marker.AddComponent<MeshFilter>().sharedMesh = _markerMesh;
                Shader shader = Shader.Find("Unlit/StenciledUnlitSprite") ?? Shader.Find("Sprites/Default");
                if (shader == null) throw new InvalidOperationException("Skynote click shader is unavailable");
                _markerMaterial = new Material(shader) { name = "IFCE_SkynoteClickMaterial", renderQueue = material.renderQueue + 1 };
                _markerMaterial.mainTexture = Texture2D.whiteTexture;
                _markerMaterial.SetInt("_ZWrite", 0); _markerMaterial.SetInt("_Cull", 0);
                _markerMaterial.SetInt("_SrcBlend", 5); _markerMaterial.SetInt("_DstBlend", 10);
                var markerRenderer = _marker.AddComponent<MeshRenderer>();
                markerRenderer.sharedMaterial = _markerMaterial;
                markerRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                markerRenderer.receiveShadows = false;
                Object.SetActive(false);
            }
            catch { Dispose(); throw; }
        }

        internal void Update(float width, float alpha)
        {
            if (!float.IsFinite(width) || width <= 0) throw new InvalidOperationException("Invalid Skynote visual width");
            if (_width != width)
            {
                // Complete native _N width deformation: preserve the left pair,
                // translate only the right pair, keep original UVs and triangles.
                _vertices[2].x = _right2 + (1f - width) * _span;
                _vertices[3].x = _right3 + (1f - width) * _span;
                _mesh.vertices = _vertices;
                _mesh.RecalculateBounds();
                _material.SetTexture(Base, width < .49f ? _short : _long);
                _material.SetFloat(Scale, width);
                Vector3 center = Object.transform.InverseTransformPoint(_backing.transform.TransformPoint(_mesh.bounds.center));
                center.z -= .002f;
                _marker.transform.localPosition = center;
                float size = Math.Min(.12f, Math.Max(.01f, _span * width * .4f));
                _marker.transform.localScale = new Vector3(size, .12f, 1f);
                _width = width;
            }
            _material.SetFloat(Opacity, alpha);
            if (_markerMaterial.HasProperty("_Color")) _markerMaterial.SetColor("_Color", new Color(1,1,1,alpha));
            if (_markerMaterial.HasProperty("_BaseColor")) _markerMaterial.SetColor("_BaseColor", new Color(1,1,1,alpha));
        }

        public void Dispose()
        {
            if (Object != null) { Object.SetActive(false); UnityEngine.Object.Destroy(Object); }
            if (_mesh != null) UnityEngine.Object.Destroy(_mesh);
            if (_markerMesh != null) UnityEngine.Object.Destroy(_markerMesh);
            if (_material != null) UnityEngine.Object.Destroy(_material);
            if (_markerMaterial != null) UnityEngine.Object.Destroy(_markerMaterial);
            Object = null; _mesh = _markerMesh = null; _material = _markerMaterial = null;
            _backing = _marker = null; _short = _long = null; _vertices = null;
        }
    }
}
