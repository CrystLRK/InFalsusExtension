using UnityEngine;
using UnityEngine.Rendering;

namespace InFalsusChartExt
{
    internal sealed class OwnedFlickOpacity
    {
        private static readonly int Opacity = Shader.PropertyToID("_Opacity");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Color = Shader.PropertyToID("_Color");
        private static MaterialPropertyBlock _block;

        private readonly MeshRenderer _plate;
        private readonly MeshRenderer _head;
        private readonly Color _headColor;
        private MeshRenderer _shadow;
        private Color _shadowColor;
        private float _bodyAlpha = float.NaN;
        private float _shadowFactor = 1f;

        private OwnedFlickOpacity(MeshRenderer plate, MeshRenderer head)
        {
            _plate = plate;
            _head = head;
            _headColor = head.sharedMaterial.GetColor(BaseColor);
        }

        internal static OwnedFlickOpacity Bind(GameObject root)
        {
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
                return null;

            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers == null || renderers.Length != 2)
                return null;

            MeshRenderer head = null;
            MeshRenderer plate = null;
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (Matches(renderer, "Shader Graphs/FlickV5", 3012, Opacity))
                    plate = renderer;
                else if (Matches(renderer, "Universal Render Pipeline/Unlit", 3012, BaseColor) &&
                         renderer.sharedMaterial.GetFloat("_Surface") == 1f &&
                         renderer.sharedMaterial.GetFloat("_ZWrite") == 0f &&
                         renderer.sharedMaterial.GetFloat("_AlphaClip") == 0f)
                    head = renderer;
            }

            return plate != null && head != null ? new OwnedFlickOpacity(plate, head) : null;
        }

        internal void BindShadow(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers == null || renderers.Length != 1 ||
                !Matches(renderers[0], "Unlit/StenciledUnlitSprite", 3006, Color))
                return;

            _shadow = renderers[0];
            _shadowColor = _shadow.sharedMaterial.GetColor(Color);
        }

        internal void Apply(float fade, float factor, bool hasShadow)
        {
            if (hasShadow && _shadow == null)
                factor = 1f;

            // _N has already submitted the normal body fade. FlickV5 uses
            // _Opacity after compositing Base and Core. Its separate head
            // uses the same native fade in the standard Unlit base color.
            float alpha = factor == 1f ? float.NaN : fade * factor;
            if (!_bodyAlpha.Equals(alpha))
            {
                if (factor == 1f)
                {
                    _plate.SetPropertyBlock(null);
                    _head.SetPropertyBlock(null);
                }
                else
                {
                    var block = _block ??= new MaterialPropertyBlock();
                    block.Clear();
                    block.SetFloat(Opacity, alpha);
                    _plate.SetPropertyBlock(block);
                    SetColor(_head, BaseColor, _headColor, alpha);
                }
                _bodyAlpha = alpha;
            }

            if (_shadow == null || _shadowFactor == factor)
                return;
            if (factor == 1f)
                _shadow.SetPropertyBlock(null);
            else
                SetColor(_shadow, Color, _shadowColor, _shadowColor.a * factor);
            _shadowFactor = factor;
        }

        private static bool Matches(MeshRenderer renderer, string shaderName, int queue, int property)
        {
            Material material = renderer == null ? null : renderer.sharedMaterial;
            return material != null && material.shader != null &&
                   material.shader.name == shaderName && material.renderQueue == queue &&
                   material.HasProperty(property) && !renderer.HasPropertyBlock();
        }

        private static void SetColor(MeshRenderer renderer, int property, Color color, float alpha)
        {
            var block = _block ??= new MaterialPropertyBlock();
            block.Clear();
            color.a = alpha;
            block.SetColor(property, color);
            renderer.SetPropertyBlock(block);
        }
    }
}
