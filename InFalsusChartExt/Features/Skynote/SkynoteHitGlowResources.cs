using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace InFalsusChartExt
{
    /// <summary>Owned URP additive material, UV mask and shared halo meshes; never changes a game material.</summary>
    internal static class SkynoteHitGlowResources
    {
        internal const int MaskSize = 256;
        internal const float HaloGain = 2f;
        private static readonly Mesh[] Frames = new Mesh[SkynoteHitGeometry.FrameCount];
        private static Material _material;
        private static Texture2D _mask;
        private static bool _attempted, _warned, _submitted;
        private static readonly string[] RequiredProperties = { "_BaseMap", "_BaseColor", "_Surface", "_SrcBlend", "_DstBlend",
            "_SrcBlendAlpha", "_DstBlendAlpha", "_ZWrite", "_Cull", "_AlphaClip" };
        private static readonly string[] RequiredPasses = { "Unlit", "DepthOnly", "DepthNormalsOnly", "MotionVectors" };
        private static int _tint;
        internal static bool HasState => _attempted || _material != null || _mask != null || Frames[0] != null;
        internal static bool Ready => _material != null && _mask != null && Frames[Frames.Length - 1] != null;
        internal static Material SharedMaterial => _material;
        internal static int TintId => _tint;
        internal static Color Tint(float alpha) => new Color(HaloGain * 70 / 255f, HaloGain * 207 / 255f, HaloGain * 247 / 255f, alpha);
        internal static Mesh Frame(int index) => Frames[index];
        internal static float MaskU(float alpha) => (Math.Clamp(alpha, 0, 1) * (MaskSize - 1) + .5f) / MaskSize;

        internal static bool Ensure(int queue, GameObject prefab)
        {
            if (Ready) return true;
            if (_attempted) return false;
            _attempted = true;
            try
            {
                Material source = FindSource(prefab, out int slot);
                Shader shader = source.shader;
                var keyword = new LocalKeyword(shader, "_SURFACE_TYPE_TRANSPARENT");
                _material = new Material(source) { name = "IFCE_SkynoteAdditiveHalo", renderQueue = queue };
                _material.SetFloat("_Surface", 1);
                _material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                _material.SetFloat("_DstBlend", (float)BlendMode.One);
                _material.SetFloat("_SrcBlendAlpha", (float)BlendMode.Zero);
                _material.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
                _material.SetFloat("_ZWrite", 0);
                _material.SetFloat("_Cull", (float)CullMode.Off);
                _material.SetFloat("_AlphaClip", 0);
                _material.SetKeyword(ref keyword, true);
                _material.SetOverrideTag("RenderType", "Transparent");
                foreach (string name in new[] { "DepthOnly", "DepthNormalsOnly", "MotionVectors" })
                    _material.SetShaderPassEnabled(name, false);
                _material.SetShaderPassEnabled("Unlit", true);
                if (_material.GetFloat("_Surface") != 1 ||
                    _material.GetFloat("_SrcBlend") != (float)BlendMode.SrcAlpha ||
                    _material.GetFloat("_DstBlend") != (float)BlendMode.One ||
                    _material.GetFloat("_SrcBlendAlpha") != (float)BlendMode.Zero ||
                    _material.GetFloat("_DstBlendAlpha") != (float)BlendMode.One ||
                    _material.GetFloat("_ZWrite") != 0 || _material.GetFloat("_Cull") != 0 ||
                    !_material.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"))
                    throw new InvalidOperationException("URP additive halo material state did not apply");

                _mask = new Texture2D(MaskSize, 1, TextureFormat.RGBA32, false)
                { name = "IFCE_SkynoteHaloMask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color[MaskSize];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(1, 1, 1, i / (float)(MaskSize - 1));
                _mask.SetPixels(new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color>(pixels));
                _mask.Apply(false, true);
                _material.SetTexture("_BaseMap", _mask);
                _material.SetTextureScale("_BaseMap", new Vector2(1, 1));
                _material.SetTextureOffset("_BaseMap", new Vector2(0, 0));
                _tint = Shader.PropertyToID("_BaseColor");
                _material.SetColor(_tint, Tint(1));
                for (int i = 0; i < Frames.Length; i++)
                {
                    var geometry = SkynoteHitGeometry.BuildHalo(i);
                    var vertices = new Vector3[geometry.Vertices.Count];
                    var uv = new Vector2[vertices.Length];
                    for (int v = 0; v < vertices.Length; v++)
                    {
                        var point = geometry.Vertices[v];
                        vertices[v] = new Vector3(point.X, point.Y, 0);
                        uv[v] = new Vector2(MaskU(point.A), .5f);
                    }
                    var mesh = new Mesh { name = "IFCE_SkynoteHaloFrame" };
                    Frames[i] = mesh;
                    mesh.vertices = vertices; mesh.uv = uv;
                    mesh.triangles = geometry.Indices.ToArray(); mesh.RecalculateBounds();
                }
                ChartExtMod.Log.Msg("[ChartExt] Skynote halo ready: source=Flick.otherStandardMeshRenderers[" + slot +
                    "] shader=" + shader.name + " supported=true rgb=SrcAlpha/One alpha=Zero/One");
                return true;
            }
            catch (Exception error)
            {
                DestroyOwned();
                if (!_warned)
                {
                    _warned = true;
                    ChartExtMod.Log.Error("[ChartExt] Skynote additive halo disabled: " + error);
                }
                return false;
            }
        }

        private static Material FindSource(GameObject prefab, out int slot)
        {
            slot = -1;
            if (prefab == null) throw new InvalidOperationException("source_template_missing");
            var source = prefab.GetComponent<IFCEFlickNoteV3>();
            if (source == null) throw new InvalidOperationException("source_flick_component_missing");
            var renderers = source.otherStandardMeshRenderers;
            if (renderers == null || renderers.Length == 0)
                throw new InvalidOperationException("source_renderer_array_missing");
            if (renderers.Length > 16) throw new InvalidOperationException("source_renderer_array_exceeds_limit");
            Material selected = null;
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null) throw new InvalidOperationException("source_renderer_missing: slot=" + i);
                if (!renderer.transform.IsChildOf(prefab.transform))
                    throw new InvalidOperationException("source_renderer_owner_mismatch: slot=" + i);
                Material material = renderer.sharedMaterial;
                if (material == null) throw new InvalidOperationException("source_material_missing: slot=" + i);
                Shader shader = material.shader;
                if (shader == null) throw new InvalidOperationException("source_shader_missing: slot=" + i);
                if (!shader.isSupported) throw new InvalidOperationException("source_shader_unsupported: slot=" + i + " shader=" + shader.name);
                foreach (string name in RequiredProperties)
                    if (!material.HasProperty(Shader.PropertyToID(name)))
                        throw new InvalidOperationException("source_property_missing: slot=" + i + " property=" + name);
                foreach (string name in RequiredPasses)
                    if (material.FindPass(name) < 0)
                        throw new InvalidOperationException("source_pass_missing: slot=" + i + " pass=" + name);
                var keyword = new LocalKeyword(shader, "_SURFACE_TYPE_TRANSPARENT");
                if (!keyword.isValid) throw new InvalidOperationException("source_transparent_keyword_missing: slot=" + i);
                if (selected != null && selected.shader.Pointer != shader.Pointer)
                    throw new InvalidOperationException("source_shader_ambiguous");
                if (selected == null) { selected = material; slot = i; }
            }
            return selected;
        }

        // Temporary acceptance evidence: once per owner, removed after runtime acceptance.
        internal static void TraceSubmission(MeshRenderer renderer, Mesh mesh, float intensity)
        {
            if (_submitted || !Ready || !float.IsFinite(intensity) || intensity <= 0 ||
                renderer == null || mesh == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                renderer.sharedMaterial == null || renderer.sharedMaterial.Pointer != _material.Pointer) return;
            _submitted = true;
            ChartExtMod.Log.Msg("[ChartExt] Skynote halo submitted: renderer=" + renderer.GetInstanceID() +
                " mesh=" + mesh.GetInstanceID() + " vertices=" + mesh.vertexCount +
                " intensity=" + intensity.ToString("0.000", CultureInfo.InvariantCulture));
        }

        private static void DestroyOwned()
        {
            for (int i = 0; i < Frames.Length; i++)
            { if (Frames[i] != null) UnityEngine.Object.Destroy(Frames[i]); Frames[i] = null; }
            if (_material != null) UnityEngine.Object.Destroy(_material);
            if (_mask != null) UnityEngine.Object.Destroy(_mask);
            _material = null; _mask = null;
        }
        internal static void Reset()
        { DestroyOwned(); _attempted = false; _warned = false; _submitted = false; _tint = 0; }
    }
}
