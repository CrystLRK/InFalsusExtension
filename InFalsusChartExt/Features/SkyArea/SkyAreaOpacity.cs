using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace InFalsusChartExt
{
    internal static class SkyAreaOpacity
    {
        internal const string BodyProperty = "_IFGroupAlpha";
        private static int _errorGeneration = -1;
        private static Shader _nativeOutput;
        private static AssetBundle _bundle;
        private static bool _attempted;

        internal enum NativeLayer { Body, Shadow, Bracket }

        internal static bool TryPrepareNativeLayer(Material source, NativeLayer layer, ref Material ownedBody,
            MaterialPropertyBlock properties, float opacity, out Material result)
        {
            result = source;
            if (source == null || source.shader == null) return false;
            if (layer == NativeLayer.Body)
            {
                // The SETCOLOR copy already implements group opacity. Never wrap it twice.
                if (SkyColorMaterials.IsFlat(source))
                {
                    properties.SetFloat(BodyProperty, opacity);
                    return true;
                }
                if (source.shader.name != "Shader Graphs/SkyArea" || !source.HasProperty("_MissingRange"))
                    return false;
                if (ownedBody == null)
                {
                    var copy = new Material(source);
                    if (TryBindNativeBody(copy) == null)
                    {
                        UnityEngine.Object.Destroy(copy);
                        return false;
                    }
                    ownedBody = copy;
                }
                ownedBody.CopyPropertiesFromMaterial(source);
                ownedBody.renderQueue = source.renderQueue;
                ownedBody.SetShaderPassEnabled("DepthNormalsOnly", source.GetShaderPassEnabled("DepthNormalsOnly"));
                ownedBody.SetShaderPassEnabled("MotionVectors", source.GetShaderPassEnabled("MotionVectors"));
                properties.SetFloat(BodyProperty, opacity);
                result = ownedBody;
                return true;
            }

            bool shadow = layer == NativeLayer.Shadow;
            if (!MatchesLayerMaterial(source, shadow)) return false;
            string property = shadow ? "_Color" : "_BaseColor";
            Color color = properties.HasColor(property) ? properties.GetColor(property) : source.GetColor(property);
            color.a *= opacity;
            properties.SetColor(property, color);
            return true;
        }

        internal sealed class NativeBody
        {
            private readonly Material _material;
            private readonly Shader _original;
            private readonly int _queue;
            private readonly bool _normals, _motion;

            internal NativeBody(Material material)
            {
                _material = material;
                _original = material.shader;
                _queue = material.renderQueue;
                _normals = material.GetShaderPassEnabled("DepthNormalsOnly");
                _motion = material.GetShaderPassEnabled("MotionVectors");
            }

            internal void Bind()
            {
                SetShader(_nativeOutput);
                if (!_material.HasProperty(BodyProperty) || _material.FindPass("Universal Forward") < 0)
                    throw new InvalidOperationException("SkyArea opacity shader is missing its output");
                _material.SetFloat(BodyProperty, 1f);
            }

            internal void Restore() => SetShader(_original);

            private void SetShader(Shader shader)
            {
                _material.shader = shader;
                _material.renderQueue = _queue;
                _material.SetShaderPassEnabled("DepthNormalsOnly", _normals);
                _material.SetShaderPassEnabled("MotionVectors", _motion);
            }
        }

        internal static NativeBody TryBindNativeBody(Material material)
        {
            if (material == null || material.shader == null || material.shader.name != "Shader Graphs/SkyArea" ||
                !material.HasProperty("_MissingRange") || !material.HasProperty("_ArchTexture") ||
                !material.HasProperty("_DotTexture") || !EnsureNativeOutput()) return null;
            var binding = new NativeBody(material);
            try
            {
                binding.Bind();
                return binding;
            }
            catch (Exception error)
            {
                binding.Restore();
                ReportFailure(error);
                return null;
            }
        }

        private static bool EnsureNativeOutput()
        {
            if (_attempted) return _nativeOutput != null;
            if (!BuildProfile.Current.SupportsFeature(VerifiedFeature.SkyAreaOpacity) ||
                SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11) return false;
            _attempted = true;
            try
            {
                _nativeOutput = EmbeddedShaderBundle.Load("IFCE.SkyAreaOpacity.bundle", "assets/skyareaopacity.shader",
                    "IFCE/SkyAreaOpacity", out _bundle);
            }
            catch (Exception error) { ReportFailure(error); }
            return _nativeOutput != null;
        }

        // The shadow and bracket shaders already blend these tint alphas in
        // Forward. Capture the unfaded color once from the owned material.
        internal sealed class Layer
        {
            private readonly MeshRenderer _renderer;
            private readonly Material _material;
            private readonly Shader _shader;
            private readonly string _property;
            private readonly Color _baseColor;
            private float _factor = 1f;

            internal Layer(MeshRenderer renderer, Material material, string property)
            {
                _renderer = renderer;
                _material = material;
                _shader = material.shader;
                _property = property;
                _baseColor = material.GetColor(property);
            }

            internal bool TryApply(float factor)
            {
                if (_factor == 1f && factor == 1f) return true;
                try
                {
                    if (_renderer == null || _material == null ||
                        _renderer.sharedMaterial != _material || _material.shader != _shader ||
                        _renderer.HasPropertyBlock())
                        return false;
                    if (_factor != factor)
                    {
                        Color color = _baseColor;
                        color.a *= factor;
                        _material.SetColor(_property, color);
                        _factor = factor;
                    }
                    return true;
                }
                catch (Exception error)
                {
                    ReportFailure(error);
                    return false;
                }
            }
        }

        internal static Layer TryBindLayer(
            MeshRenderer[] renderers, List<Material> ownedMaterials, bool shadow)
        {
            if (renderers == null || renderers.Length != 1) return null;
            try
            {
                MeshRenderer renderer = renderers[0];
                if (renderer == null || renderer.HasPropertyBlock()) return null;
                var slots = renderer.sharedMaterials;
                if (slots == null || slots.Length != 1) return null;
                Material material = null;
                foreach (Material clone in ownedMaterials)
                {
                    if (clone != slots[0]) continue;
                    material = clone;
                    break;
                }
                return MatchesLayerMaterial(material, shadow)
                    ? new Layer(renderer, material, shadow ? "_Color" : "_BaseColor") : null;
            }
            catch (Exception error)
            {
                ReportFailure(error);
                return null;
            }
        }

        private static bool MatchesLayerMaterial(Material material, bool shadow)
        {
            if (material == null || material.shader == null ||
                !material.HasProperty(shadow ? "_Color" : "_BaseColor")) return false;
            if (shadow)
                return material.shader.name == "Unlit/StenciledUnlitSprite" &&
                    material.renderQueue == 3006 && material.passCount == 1 &&
                    material.GetFloat("_Stencil") == 0f && material.GetFloat("_ZTest") == 4f;

            return material.shader.name == "Universal Render Pipeline/Unlit" &&
                material.renderQueue == 3012 && material.passCount == 4 &&
                material.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") &&
                material.GetFloat("_Surface") == 1f && material.GetFloat("_ZWrite") == 0f &&
                material.GetFloat("_SrcBlend") == (float)BlendMode.SrcAlpha &&
                material.GetFloat("_DstBlend") == (float)BlendMode.OneMinusSrcAlpha &&
                material.GetFloat("_SrcBlendAlpha") == (float)BlendMode.One &&
                material.GetFloat("_DstBlendAlpha") == (float)BlendMode.OneMinusSrcAlpha;
        }

        private static void ReportFailure(Exception error)
        {
            if (_errorGeneration == ChartExtState.ChartGeneration)
                return;
            _errorGeneration = ChartExtState.ChartGeneration;
            ChartExtMod.Log.Warning("[ChartExt] SkyArea opacity: " + error.Message);
        }
    }
}
