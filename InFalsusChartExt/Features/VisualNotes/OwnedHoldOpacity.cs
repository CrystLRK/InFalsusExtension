using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace InFalsusChartExt
{
    /// <summary>Applies group opacity to the finished renderers of one Hold.</summary>
    internal sealed class OwnedHoldOpacity
    {
        private const string GameAssembly = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        internal const string OpacityProperty = "_IFGroupAlpha";
        private const string BaseColor = "_BaseColor";
        private const string HoldShader = "Shader Graphs/HoldNoteShaderGraph";
        private const string SurfaceKeyword = "_SURFACE_TYPE_TRANSPARENT";
        private static Shader _shader;
        private static AssetBundle _bundle;
        private static bool _attempted;
        private readonly Layer[] _layers;
        private float _opacity = float.NaN;

        private OwnedHoldOpacity(Layer[] layers) { _layers = layers; }

        private sealed class Layer
        {
            internal MeshRenderer Renderer;
            internal Material Material;
            internal Shader SourceShader;
            internal int Queue;
            internal bool Body;
            internal bool Depth, Normals, Motion, Shadow, WasMuted;
            internal Color GuideColor;
        }

        internal static OwnedHoldOpacity TryBindOwned(GameObject root, MeshRenderer front, MeshRenderer middle,
            MeshRenderer back, List<Material> owned)
        {
            if (root == null || front == null || middle == null || back == null || !EnsureShader()) return null;
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers == null || (renderers.Length != 3 && renderers.Length != 5)) return null;
            var layers = new Layer[renderers.Length];
            int bodyCount = 0;
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                bool body = renderer == front || renderer == middle || renderer == back;
                Material material = renderer?.sharedMaterial;
                if (!Matches(material, body) || !IsOwned(owned, material) ||
                    renderer.sharedMaterials?.Length != 1)
                    return null;
                for (int j = 0; j < i; j++)
                    if (layers[j].Material == material) return null;
                layers[i] = Capture(renderer, material, body);
                if (body) bodyCount++;
            }
            if (bodyCount != 3) return null;

            try
            {
                foreach (Layer layer in layers)
                    if (layer.Body)
                        BindBody(layer);
                return new OwnedHoldOpacity(layers);
            }
            catch (Exception error)
            {
                foreach (Layer layer in layers)
                    if (layer.Body && layer.Material != null && layer.Material.shader == _shader)
                        RestoreBody(layer);
                ChartExtMod.Log.Warning("[ChartExt] Hold opacity binding failed: " + error.Message);
                return null;
            }
        }

        internal void Apply(float opacity)
        {
            if (_opacity == opacity) return;
            foreach (Layer layer in _layers)
            {
                if (layer.Renderer == null || layer.Material == null || layer.Renderer.sharedMaterial != layer.Material)
                    return;
            }
            foreach (Layer layer in _layers)
            {
                layer.Renderer.forceRenderingOff = layer.WasMuted || opacity == 0f;
                if (layer.Body)
                    layer.Material.SetFloat(OpacityProperty, opacity);
                else
                    layer.Material.SetColor(BaseColor, WithOpacity(layer.GuideColor, opacity));
            }
            _opacity = opacity;
        }

        internal static bool Matches(Material material, bool body)
        {
            if (material == null || material.shader == null || !material.IsKeywordEnabled(SurfaceKeyword) ||
                material.GetFloat("_Surface") != 1f || material.GetFloat("_ZWrite") != 0f ||
                material.GetFloat("_SrcBlend") != (float)BlendMode.SrcAlpha ||
                material.GetFloat("_DstBlend") != (float)BlendMode.OneMinusSrcAlpha)
                return false;
            return body
                ? material.shader.name == HoldShader && material.renderQueue >= 3002 && material.renderQueue <= 3004
                : material.shader.name == "Universal Render Pipeline/Unlit" && material.renderQueue == 3001 &&
                    material.HasProperty(BaseColor);
        }

        internal static Material TryCopyBody(Material source)
        {
            if (!Matches(source, true) || !EnsureShader()) return null;
            var copy = new Material(source);
            try
            {
                BindBody(Capture(null, copy, true));
                return copy;
            }
            catch
            {
                UnityEngine.Object.Destroy(copy);
                throw;
            }
        }

        internal static void CopyBodyInputs(Material source, Material destination)
        {
            destination.CopyPropertiesFromMaterial(source);
            destination.EnableKeyword(SurfaceKeyword);
            destination.SetShaderPassEnabled("DepthOnly", source.GetShaderPassEnabled("DepthOnly"));
            destination.SetShaderPassEnabled("DepthNormalsOnly", source.GetShaderPassEnabled("DepthNormalsOnly"));
            destination.SetShaderPassEnabled("MotionVectors", source.GetShaderPassEnabled("MotionVectors"));
            destination.SetShaderPassEnabled("ShadowCaster", source.GetShaderPassEnabled("ShadowCaster"));
        }

        internal static void SetGuideOpacity(MaterialPropertyBlock block, Material source, float opacity)
        {
            Color color = block.HasColor(BaseColor) ? block.GetColor(BaseColor) : source.GetColor(BaseColor);
            block.SetColor(BaseColor, WithOpacity(color, opacity));
        }

        private static Color WithOpacity(Color color, float opacity)
        {
            color.a *= opacity;
            return color;
        }

        private static Layer Capture(MeshRenderer renderer, Material material, bool body) => new Layer
        {
            Renderer = renderer, Material = material, SourceShader = material.shader, Body = body,
            Queue = material.renderQueue, Depth = material.GetShaderPassEnabled("DepthOnly"),
            Normals = material.GetShaderPassEnabled("DepthNormalsOnly"),
            Motion = material.GetShaderPassEnabled("MotionVectors"),
            Shadow = material.GetShaderPassEnabled("ShadowCaster"),
            WasMuted = renderer != null && renderer.forceRenderingOff,
            GuideColor = body ? Color.white : material.GetColor(BaseColor),
        };

        private static void BindBody(Layer layer)
        {
            Material material = layer.Material;
            material.shader = _shader;
            if (material.shader != _shader || !material.HasProperty(OpacityProperty) ||
                material.FindPass("Universal Forward") < 0)
                throw new InvalidOperationException("Hold opacity shader is missing its output");
            RestoreState(layer);
            material.SetFloat(OpacityProperty, 1f);
        }

        private static void RestoreBody(Layer layer)
        {
            layer.Material.shader = layer.SourceShader;
            RestoreState(layer);
        }

        private static void RestoreState(Layer layer)
        {
            Material material = layer.Material;
            material.renderQueue = layer.Queue;
            material.EnableKeyword(SurfaceKeyword);
            material.SetShaderPassEnabled("DepthOnly", layer.Depth);
            material.SetShaderPassEnabled("DepthNormalsOnly", layer.Normals);
            material.SetShaderPassEnabled("MotionVectors", layer.Motion);
            material.SetShaderPassEnabled("ShadowCaster", layer.Shadow);
        }

        private static bool IsOwned(List<Material> owned, Material material)
        {
            foreach (Material clone in owned)
                if (clone == material) return true;
            return false;
        }

        private static bool EnsureShader()
        {
            if (_attempted) return _shader != null;
            if (!string.Equals(BuildProfile.Current?.GameAssemblyHash, GameAssembly, StringComparison.OrdinalIgnoreCase) ||
                SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
                return false;
            _attempted = true;
            try
            {
                _shader = EmbeddedShaderBundle.Load("IFCE.HoldOpacity.bundle", "assets/holdopacity.shader",
                    "IFCE/HoldOpacity", out _bundle);
            }
            catch (Exception error)
            {
                ChartExtMod.Log.Warning("[ChartExt] Hold opacity resource unavailable: " + error.Message);
            }
            return _shader != null;
        }
    }
}
