using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
#if MELONLOADER
using HubFeature = Il2Cpp.CommandBufferHubFeature;
using NativePassData = IfceRef0010.IfceRef0352.IfceRef0353;
using NativeDrawTarget = IfceRef0010.IfceRef0352.IfceRef0252;
#else
using HubFeature = CommandBufferHubFeature;
#if LAYER_CANVAS
using NativePassData = IfceRef0413.IfceRef0352.IfceRef0353;
using NativeDrawTarget = IfceRef0413.IfceRef0352.IfceRef0252;
#else
using NativePassData = IfceRef0011.IfceRef0352.IfceRef0353;
using NativeDrawTarget = IfceRef0011.IfceRef0352.IfceRef0252;
#endif
#endif

namespace InFalsusChartExt
{
    /// <summary>Own Hub registration and the original two-stage raster protocol, without a controller hook.</summary>
    internal sealed class SpecialScreenRenderGraph : IDisposable
    {
        private readonly SpecialScreenResources _resources;
        private readonly HubFeature.RecordGraphAction _record;
        private readonly NativeDrawTarget _drawTarget;
        private readonly BaseRenderFunc<NativePassData, RasterGraphContext> _effectDraw, _copyDraw;
        private readonly HubFeature.Hub.Handle _handle;
        private bool _disposed;
        private int _errors;
        private readonly CommonScreenRenderGraph _common;
        private readonly SpecialScreenTimeline _timeline;
        internal bool Failed { get; private set; }

        internal SpecialScreenRenderGraph(SpecialScreenResources resources, SpecialScreenTimeline timeline = null)
        {
            _resources = resources;
            _timeline = timeline;
#if !LAYER_CANVAS
            if (timeline != null) _common = new CommonScreenRenderGraph(resources, timeline);
#endif
            // These complete native callbacks read only our DTO and native context.
            // RasterGraphContext must never cross an Il2Cpp-to-managed delegate thunk.
            _drawTarget = new NativeDrawTarget();
            _effectDraw = BindNativeDraw("IfceLookup0130");
            _copyDraw = BindNativeDraw("IfceLookup0131");
            _record = (Action<RenderGraph, ContextContainer>)Record;
            // Original special-scene registration uses MainCamera and literal event 600.
            _handle = HubFeature.Hub.AddRenderGraph(resources.Camera, (RenderPassEvent)600, _record);
#if LAYER_CANVAS
            if (resources.NeedsCommon && timeline != null)
            {
                try { _common = new CommonScreenRenderGraph(resources, timeline); }
                catch (Exception error) { ScreenResourceNotice.Report("common.* / " + error.Message); }
            }
#endif
        }

        private BaseRenderFunc<NativePassData, RasterGraphContext> BindNativeDraw(string fieldName)
        {
            try
            {
                FieldInfo field = typeof(NativeDrawTarget).GetField(fieldName,
                    BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (field == null || field.FieldType != typeof(IntPtr))
                    throw new MissingFieldException(typeof(NativeDrawTarget).FullName, fieldName);
                IntPtr method = (IntPtr)field.GetValue(null);
                if (method == IntPtr.Zero) throw new InvalidOperationException("原生方法元数据为空");
                // Current original constructor (RVA 0xDE2490) takes RuntimeMethod*, not a function VA.
                return new BaseRenderFunc<NativePassData, RasterGraphContext>(_drawTarget, method);
            }
            catch (Exception error)
            {
                throw new InvalidOperationException("screen原生绘制委托绑定失败：" + fieldName, error);
            }
        }

        private void Record(RenderGraph graph, ContextContainer context)
        {
            if (_disposed || Failed || !_resources.Active || (_resources.OrderedPost.Count == 0 && (_timeline == null || !_timeline.CommonActive))) return;
            try
            {
                var camera = context.Get<UniversalCameraData>();
                if (camera.camera == null || camera.camera.GetInstanceID() != _resources.CameraId) return;
                var data = context.Get<UniversalResourceData>();
                TextureHandle color = data.activeColorTexture;
                RenderTextureDescriptor descriptor = camera.cameraTargetDescriptor;
                descriptor.depthBufferBits = 0;
                if (descriptor.width <= 0 || descriptor.height <= 0) return;
                bool commonRecorded = false;
                foreach (var family in _resources.OrderedPost)
                {
                    if (!commonRecorded && _timeline != null && _timeline.CommonOrder > 0 && _timeline.CommonOrder < family.PostOrder)
                    { RecordCommon(graph, context, camera, color); commonRecorded = true; }
                    if (!family.Ready || family.PostMaterial == null) continue;
                    if (family.PostMaterial.passCount < 1)
                        throw new InvalidOperationException("本谱后处理材质没有可绘制pass");
                    TextureHandle temporary = UniversalRenderer.CreateRenderGraphTexture(
                        graph, descriptor, "_IfceSpecialScreenTemp", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                    AddPass(graph, color, temporary, family.PostMaterial, _effectDraw, "Ifce.SpecialScreen.Effect", false);
                    AddPass(graph, color, temporary, family.PostMaterial, _copyDraw, "Ifce.SpecialScreen.Copy", true);
#if LAYER_CANVAS
                    SpecialScreenRuntime.TraceSubmitted(family.Spec.Name);
#endif
                }
                if (!commonRecorded) RecordCommon(graph, context, camera, color);
            }
            catch (Exception error)
            {
                Failed = true;
                Report(error);
            }
        }

        private void RecordCommon(RenderGraph graph, ContextContainer context, UniversalCameraData camera, TextureHandle color)
        {
            if (_common != null && _common.TryRecord(graph, context, camera, color, out var output))
            {
                AddPass(graph, color, output, _common.Material, _copyDraw, "Ifce.Common.Copy", true);
            }
        }

        private static void AddPass(RenderGraph graph, TextureHandle source, TextureHandle temporary, Material material,
            BaseRenderFunc<NativePassData, RasterGraphContext> draw, string name, bool copyBack)
        {
            TextureHandle input = copyBack ? temporary : source;
            TextureHandle output = copyBack ? source : temporary;
            var builder = graph.AddRasterRenderPass<NativePassData>(name, out var data, "SpecialScreenRenderGraph.cs", 0);
            try
            {
                // New data instances of the existing compiled DTO; no original instance is reused or written.
                // Both original callbacks receive source+temporary in these same fields.
                // The effect callback reads _yLA; the copy callback reads _YLA.
                data.IfceRef0354 = material; data.IfceRef0355 = source; data.IfceRef0356 = temporary;
                var usage = builder.Cast<IBaseRenderGraphBuilder>();
                usage.UseTexture(ref input, AccessFlags.Read);
                usage.AllowPassCulling(false);
                builder.Cast<IRenderAttachmentRenderGraphBuilder>().SetRenderAttachment(output, 0, copyBack ? AccessFlags.ReadWrite : AccessFlags.Write);
                builder.SetRenderFunc(draw);
            }
            finally { builder.Cast<Il2CppSystem.IDisposable>().Dispose(); }
        }

        private void Report(Exception error)
        {
            if (_errors++ < 3) ChartExtMod.Log.Error("[ChartExt] Special screen rendering failed: " + error);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { HubFeature.Hub.Remove(_handle); }
            finally { _common?.Dispose(); }
        }
    }
}
