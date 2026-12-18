using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
#if LAYER_CANVAS
using PP = UnityEngine.Rendering.Universal.BloomPostProcessPass;
#else
using PP = UnityEngine.Rendering.Universal.PostProcessPassRenderGraph;
#endif

namespace InFalsusChartExt
{
    /// <summary>Owned copy of the complete 1.0.7 Gaussian callback, using explicit RTHandle references.</summary>
    internal sealed class CommonScreenGaussianDraw : IDisposable
    {
        private readonly RTHandle[] _up = new RTHandle[6], _down = new RTHandle[6];
        private readonly int _generation = ChartExtState.ChartGeneration;
        private readonly int _lowMipId = PP.ShaderConstants._SourceTexLowMip;
        private bool _executing, _failed, _disposed;
        private string _stage = "not-started", _sourceState = "not-read", _targetState = "not-read", _lowState = "not-read";
        private int _mip = -1, _pass = -1, _count, _completedDraws;
        internal bool Cancelled => _disposed || _generation != ChartExtState.ChartGeneration;

        private void Stage(string stage, int mip = -1, int pass = -1)
        {
            _stage = stage; _mip = mip; _pass = pass;
            _sourceState = _targetState = _lowState = "not-read";
        }

        private void EnsureActive()
        {
            if (_disposed || _failed || _generation != ChartExtState.ChartGeneration)
                throw new InvalidOperationException("独立Bloom执行所有者已失效");
        }

        private RTHandle Resolve(TextureHandle handle, bool source)
        {
            string state = "invalid-handle";
            if (source) _sourceState = state; else _targetState = state;
            if (!handle.IsValid()) throw new InvalidOperationException("独立Bloom纹理句柄无效");
            state = "resolving";
            if (source) _sourceState = state; else _targetState = state;
            RTHandle result = (RTHandle)handle;
            state = result == null ? "null" : "resolved";
            if (source) _sourceState = state; else _targetState = state;
            if (result == null) throw new InvalidOperationException("独立Bloom纹理未解析为RTHandle");
            return result;
        }

        private void Draw(CommandBuffer command, RTHandle source, RTHandle target, Material material,
            string stage, int mip, int pass)
        {
            EnsureActive();
            Stage(stage, mip, pass);
            _sourceState = source == null ? "null" : "resolved";
            _targetState = target == null ? "null" : "resolved";
            if (pass == 3) _lowState = "bound";
            if (source == null || target == null) throw new InvalidOperationException("独立Bloom绘制引用为空");
            Blitter.BlitCameraTexture(command, source, target, RenderBufferLoadAction.DontCare,
                RenderBufferStoreAction.Store, material, pass);
            _completedDraws++;
        }

        internal void Execute(PP.BloomPassData data, UnsafeGraphContext context)
        {
            if (_disposed || _failed || _generation != ChartExtState.ChartGeneration) return;
            if (_executing)
            {
                _failed = true;
                throw new InvalidOperationException("独立Bloom禁止同实例重入");
            }
            _executing = true;
            try
            {
                Stage("validate"); _count = 0; _completedDraws = 0;
                if (data == null || context == null || context.cmd == null)
                    throw new InvalidOperationException("独立Bloom缺少执行数据或上下文");
#if LAYER_CANVAS
                var pyramid = data.mipPyramid ?? throw new InvalidOperationException("Missing Bloom pyramid");
                int count = pyramid.mipCount; _count = count;
                var up = pyramid.mipUpTextures; var down = pyramid.mipDownTextures;
                Material material = data.material;
                var upsample = data.mipMaterials;
#else
                int count = data.mipCount; _count = count;
                var up = data.bloomMipUp; var down = data.bloomMipDown;
                Material material = data.material;
                var upsample = data.upsampleMaterials;
#endif
                if (count < 1 || count > 6 || down == null || down.Length < count || material == null ||
                    (count > 1 && (up == null || up.Length < count || upsample == null || upsample.Length < count - 1)))
                    throw new InvalidOperationException("独立Bloom层数、数组或材质无效");
                if (count > 1)
                    for (int i = 0; i < count - 1; i++)
                    {
                        Stage("validate-upsample", i, 3);
                        if (upsample[i] == null) throw new InvalidOperationException("独立Bloom升采样材质为空");
                    }

                Stage("command");
                CommandBuffer command = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
                if (command == null || command.m_Ptr == IntPtr.Zero)
                    throw new InvalidOperationException("独立Bloom命令缓冲不可用");
                Stage("resolve-source");
                RTHandle source = Resolve(data.sourceTexture, true);
                for (int i = 0; i < count; i++)
                {
                    Stage("resolve-down", i); _down[i] = Resolve(down[i], false);
                    if (count > 1) { Stage("resolve-up", i); _up[i] = Resolve(up[i], false); }
                }

                // Native callback 0x2095BBF: prefilter, then both downsample directions for each level.
                Draw(command, source, _down[0], material, "prefilter", 0, 0);
                for (int i = 1; i < count; i++)
                {
                    Draw(command, _down[i - 1], _up[i], material, "horizontal", i, 1);
                    Draw(command, _up[i], _down[i], material, "vertical", i, 2);
                }
                // Native callback 0x2095F1F/0x2095F8C: bind the lower mip, then accumulate upward.
                for (int j = count - 2; j >= 0; j--)
                {
                    EnsureActive(); Stage("bind-low", j, 3);
                    TextureHandle lowHandle = j == count - 2 ? down[j + 1] : up[j + 1];
                    _lowState = "resolving";
                    Texture low = (Texture)lowHandle;
                    _lowState = low == null ? "null" : "resolved";
                    if (low == null) throw new InvalidOperationException("独立Bloom低层纹理为空");
                    upsample[j].SetTexture(_lowMipId, low);
                    Draw(command, _down[j], _up[j], upsample[j], "upsample", j, 3);
                }
                EnsureActive(); Stage("complete");
            }
            catch { _failed = true; throw; }
            finally
            {
                Array.Clear(_up, 0, _up.Length); Array.Clear(_down, 0, _down.Length);
                _executing = false;
            }
        }

        internal object Describe() => new { stage = _stage, mip = _mip, shaderPass = _pass, mipCount = _count,
            sourceState = _sourceState, targetState = _targetState, lowMipState = _lowState,
            completedDraws = _completedDraws, failed = _failed, disposed = _disposed, generation = _generation };

        public void Dispose()
        {
            _disposed = true;
            Array.Clear(_up, 0, _up.Length); Array.Clear(_down, 0, _down.Length);
        }
    }
}
