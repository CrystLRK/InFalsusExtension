using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using NativeBlit = UnityEngine.Rendering.RenderGraphModule.Util.RenderGraphUtils;

namespace InFalsusChartExt
{
    /// <summary>Independent subset of the 1.0.7 material-blit builder for one 2D slice/mip.</summary>
    internal sealed class ScreenMaterialBlit
    {
        private readonly NativeBlit.__c _target = new();
        private readonly BaseRenderFunc<NativeBlit.BlitMaterialPassData, UnsafeGraphContext> _draw;
        private readonly MaterialPropertyBlock _properties = new();
        internal ScreenMaterialBlit()
        {
#if LAYER_CANVAS
            _draw = Bind<NativeBlit.BlitMaterialPassData, UnsafeGraphContext>(_target, "b__20_0");
#else
            _draw = Bind<NativeBlit.BlitMaterialPassData, UnsafeGraphContext>(_target, "b__21_0");
#endif
        }

        internal static BaseRenderFunc<T, TContext> Bind<T, TContext>(Il2CppSystem.Object target, string marker)
            where T : Il2CppSystem.Object, new()
        {
            FieldInfo selected = null;
            foreach (var field in target.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                if (field.Name.StartsWith("NativeMethodInfoPtr_", StringComparison.Ordinal) && field.Name.Contains(marker, StringComparison.Ordinal))
                {
                    if (selected != null) throw new InvalidOperationException("原生回调元数据歧义：" + marker);
                    selected = field;
                }
            if (selected == null || selected.FieldType != typeof(IntPtr)) throw new MissingFieldException("缺少原生回调：" + marker);
            IntPtr metadata = (IntPtr)selected.GetValue(null);
            if (metadata == IntPtr.Zero) throw new InvalidOperationException("原生回调元数据为空：" + marker);
            return new BaseRenderFunc<T, TContext>(target, metadata);
        }

        internal void Add(RenderGraph graph, TextureHandle source, TextureHandle destination, Material material, int shaderPass, string name)
        {
            if (material == null || shaderPass < 0 || shaderPass >= material.passCount)
                throw new InvalidOperationException("独立Blit材质/pass无效");
            var builder = graph.AddUnsafePass<NativeBlit.BlitMaterialPassData>(name, out var data, "ScreenMaterialBlit.cs", 0);
            try
            {
                data.source = source; data.destination = destination;
                data.material = material; data.shaderPass = shaderPass; data.propertyBlock = _properties;
                data.scale = Vector2.one; data.offset = Vector2.zero;
                data.sourceSlice = 0; data.destinationSlice = 0; data.numSlices = 1;
                data.sourceMip = 0; data.destinationMip = 0; data.numMips = 1;
                data.sourceTexturePropertyID = Shader.PropertyToID("_BlitTexture");
                data.sourceSlicePropertyID = Shader.PropertyToID("_BlitTexArraySlice");
                data.sourceMipPropertyID = Shader.PropertyToID("_BlitMipLevel");
                data.scaleBiasPropertyID = Shader.PropertyToID("_BlitScaleBias");
                data.geometry = NativeBlit.FullScreenGeometryType.ProceduralTriangle; data.isXR = false;
                var usage = builder.Cast<IBaseRenderGraphBuilder>();
                if (source.IsValid()) usage.UseTexture(ref source, AccessFlags.Read);
                usage.UseTexture(ref destination, AccessFlags.Write);
                usage.AllowPassCulling(false);
                builder.SetRenderFunc(_draw);
            }
            finally { builder.Cast<Il2CppSystem.IDisposable>().Dispose(); }
        }
    }
}
