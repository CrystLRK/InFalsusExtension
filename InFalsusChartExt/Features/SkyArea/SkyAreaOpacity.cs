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
                if (material == null || material.shader == null) return null;

                string property = shadow ? "_Color" : "_BaseColor";
                if (!material.HasProperty(property)) return null;
                if (shadow)
                {
                    if (material.shader.name != "Unlit/StenciledUnlitSprite" ||
                        material.renderQueue != 3006 || material.passCount != 1 ||
                        material.GetFloat("_Stencil") != 0f || material.GetFloat("_ZTest") != 4f)
                        return null;
                }
                else if (material.shader.name != "Universal Render Pipeline/Unlit" ||
                    material.renderQueue != 3012 || material.passCount != 4 ||
                    !material.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT") ||
                    material.GetFloat("_Surface") != 1f || material.GetFloat("_ZWrite") != 0f ||
                    material.GetFloat("_SrcBlend") != (float)BlendMode.SrcAlpha ||
                    material.GetFloat("_DstBlend") != (float)BlendMode.OneMinusSrcAlpha ||
                    material.GetFloat("_SrcBlendAlpha") != (float)BlendMode.One ||
                    material.GetFloat("_DstBlendAlpha") != (float)BlendMode.OneMinusSrcAlpha)
                {
                    return null;
                }
                return new Layer(renderer, material, property);
            }
            catch (Exception error)
            {
                ReportFailure(error);
                return null;
            }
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
