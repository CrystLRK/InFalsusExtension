using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using PP = UnityEngine.Rendering.Universal.PostProcessPassRenderGraph;

namespace InFalsusChartExt
{
    /// <summary>Chart-owned copies of URP preparation and native render DTO protocols, never VolumeManager.</summary>
    internal sealed class CommonScreenRenderGraph : IDisposable
    {
        private const int LutSize = 32;
        private static class PropertyIds
        {
            internal static readonly int Bloom_Params = Shader.PropertyToID("_Bloom_Params");
            internal static readonly int ChannelMixerBlue = Shader.PropertyToID("_ChannelMixerBlue");
            internal static readonly int ChannelMixerGreen = Shader.PropertyToID("_ChannelMixerGreen");
            internal static readonly int ChannelMixerRed = Shader.PropertyToID("_ChannelMixerRed");
            internal static readonly int ColorBalance = Shader.PropertyToID("_ColorBalance");
            internal static readonly int ColorFilter = Shader.PropertyToID("_ColorFilter");
            internal static readonly int CurveBlue = Shader.PropertyToID("_CurveBlue");
            internal static readonly int CurveGreen = Shader.PropertyToID("_CurveGreen");
            internal static readonly int CurveHueVsHue = Shader.PropertyToID("_CurveHueVsHue");
            internal static readonly int CurveHueVsSat = Shader.PropertyToID("_CurveHueVsSat");
            internal static readonly int CurveLumVsSat = Shader.PropertyToID("_CurveLumVsSat");
            internal static readonly int CurveMaster = Shader.PropertyToID("_CurveMaster");
            internal static readonly int CurveRed = Shader.PropertyToID("_CurveRed");
            internal static readonly int CurveSatVsSat = Shader.PropertyToID("_CurveSatVsSat");
            internal static readonly int Gain = Shader.PropertyToID("_Gain");
            internal static readonly int Gamma = Shader.PropertyToID("_Gamma");
            internal static readonly int Grain_Params = Shader.PropertyToID("_Grain_Params");
            internal static readonly int Grain_Texture = Shader.PropertyToID("_Grain_Texture");
            internal static readonly int Grain_TilingParams = Shader.PropertyToID("_Grain_TilingParams");
            internal static readonly int Highlights = Shader.PropertyToID("_Highlights");
            internal static readonly int HueSatCon = Shader.PropertyToID("_HueSatCon");
            internal static readonly int Lift = Shader.PropertyToID("_Lift");
            internal static readonly int Lut_Params = Shader.PropertyToID("_Lut_Params");
            internal static readonly int Midtones = Shader.PropertyToID("_Midtones");
            internal static readonly int Params = Shader.PropertyToID("_Params");
            internal static readonly int ShaHiLimits = Shader.PropertyToID("_ShaHiLimits");
            internal static readonly int Shadows = Shader.PropertyToID("_Shadows");
            internal static readonly int SplitHighlights = Shader.PropertyToID("_SplitHighlights");
            internal static readonly int SplitShadows = Shader.PropertyToID("_SplitShadows");
            internal static readonly int Vignette_Params1 = Shader.PropertyToID("_Vignette_Params1");
            internal static readonly int Vignette_Params2 = Shader.PropertyToID("_Vignette_Params2");
        }

        private readonly SpecialScreenResources _resources;
        private readonly SpecialScreenTimeline _timeline;
        private readonly TextureHandle[] _up = new TextureHandle[6], _down = new TextureHandle[6];
        private readonly float[] _lastColor = new float[7];
        private readonly Il2CppStructArray<TextureHandle> _nativeUp = new(6), _nativeDown = new(6);
        private readonly Il2CppReferenceArray<Material> _upsample = new(6);
        private PP.__c _target;
        private BaseRenderFunc<PP.BloomPassData, UnsafeGraphContext> _bloomDraw;
        private CommonScreenGaussianDraw _gaussian;
        private BaseRenderFunc<PP.UberPostPassData, RasterGraphContext> _uberDraw;
        private ScreenMaterialBlit _blit;
        private Material _uber, _bloom, _lutMaterial;
        private RenderTexture _lut;
        private RTHandle _lutHandle;
        private PostProcessData _data;
        private ColorCurves _curves;
        private WhiteBalance _white;
        private ChannelMixer _mixer;
        private LiftGammaGain _lift;
        private ShadowsMidtonesHighlights _shadows;
        private SplitToning _split;
        private bool _failed, _disposed, _initialized, _lutValid;
        private readonly CancellationTokenSource _cancel = new();
        private Task<string> _verification;
        private bool _bloomFailed;
        private LocalKeyword _bloomAlpha;
        private int _unsupportedMasks;
        private readonly System.Collections.Generic.Dictionary<string, LocalKeyword> _keywords = new(StringComparer.Ordinal);
        private void Keyword(string name, bool enabled) { var keyword = _keywords[name]; _uber.SetKeyword(ref keyword, enabled); }
        internal Material Material => _uber;

        internal CommonScreenRenderGraph(SpecialScreenResources resources, SpecialScreenTimeline timeline)
        { _resources = resources; _timeline = timeline; }
        private bool On(int id) => _timeline.Common(id).Active;
        private float V(int id, int component) => _timeline.Common(id).Value[component];

        private static Material Copy(Shader shader, string expected, int passes)
        {
            if (shader == null || shader.name != expected || !shader.isSupported)
                throw new InvalidOperationException("公共screen Shader不可用：" + expected);
            var material = new Material(shader) { name = "Ifce.Common." + expected };
            if (material.passCount < passes) { UnityEngine.Object.Destroy(material); throw new InvalidOperationException("Shader pass缺失：" + expected); }
            return material;
        }

        private void Initialize()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline.TryCast<UniversalRenderPipelineAsset>();
            if (pipeline == null) throw new InvalidOperationException("当前相机非URP");
            var extra = _resources.Camera.GetComponent<UniversalAdditionalCameraData>();
            int index = extra == null || extra.m_RendererIndex < 0 ? pipeline.m_DefaultRendererIndex : extra.m_RendererIndex;
            var list = pipeline.m_RendererDataList;
            if (list == null || index < 0 || index >= list.Length) throw new InvalidOperationException("相机renderer索引无效");
            var renderer = list[index]?.TryCast<UniversalRendererData>();
            _data = renderer?.postProcessData;
            if (_data?.shaders == null) throw new InvalidOperationException("相机PostProcessData缺失");
            _uber = Copy(_data.shaders.uberPostPS, "Hidden/Universal Render Pipeline/UberPost", 1);
            foreach (string name in new[] { "_BLOOM_HQ","_BLOOM_HQ_DIRT","_BLOOM_LQ","_BLOOM_LQ_DIRT","_FILM_GRAIN","_HDR_GRADING","_LINEAR_TO_SRGB_CONVERSION","_TONEMAP_ACES","_TONEMAP_NEUTRAL","_USE_FAST_SRGB_LINEAR_CONVERSION" }) _keywords.Add(name, new LocalKeyword(_uber.shader, name));
            _lutMaterial = Copy(_data.shaders.lutBuilderLdrPS, "Hidden/Universal Render Pipeline/LutBuilderLdr", 1);
            _white = ScriptableObject.CreateInstance<WhiteBalance>();
            _mixer = ScriptableObject.CreateInstance<ChannelMixer>();
            _lift = ScriptableObject.CreateInstance<LiftGammaGain>();
            _shadows = ScriptableObject.CreateInstance<ShadowsMidtonesHighlights>();
            _split = ScriptableObject.CreateInstance<SplitToning>();
            _curves = ScriptableObject.CreateInstance<ColorCurves>();
            _lut = new RenderTexture(LutSize * LutSize, LutSize, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) {
                name = "Ifce.Common.Lut", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            if (!_lut.Create()) throw new InvalidOperationException("独立LUT纹理创建失败");
            _lutHandle = RTHandles.Alloc(_lut);
            _target = new PP.__c();
            _uberDraw = ScreenMaterialBlit.Bind<PP.UberPostPassData, RasterGraphContext>(_target, "b__104_0");
            _blit = new ScreenMaterialBlit();
            NeutralLutInputs();
            _initialized = true;
        }

        private void NeutralLutInputs()
        {
            var balance = ColorUtils.ColorBalanceToLMSCoeffs(_white.temperature.value, _white.tint.value);
            _lutMaterial.SetVector(PropertyIds.ColorBalance, new Vector4(balance.x, balance.y, balance.z, 0));
            _lutMaterial.SetVector(PropertyIds.ChannelMixerRed, new Vector4(_mixer.redOutRedIn.value, _mixer.redOutGreenIn.value, _mixer.redOutBlueIn.value, 0) / 100);
            _lutMaterial.SetVector(PropertyIds.ChannelMixerGreen, new Vector4(_mixer.greenOutRedIn.value, _mixer.greenOutGreenIn.value, _mixer.greenOutBlueIn.value, 0) / 100);
            _lutMaterial.SetVector(PropertyIds.ChannelMixerBlue, new Vector4(_mixer.blueOutRedIn.value, _mixer.blueOutGreenIn.value, _mixer.blueOutBlueIn.value, 0) / 100);
            Vector4 lift = _lift.lift.value, gamma = _lift.gamma.value, gain = _lift.gain.value;
            CommonScreenColorPreparation.PrepareLiftGammaGain(lift, gamma, gain,
                out Vector4 preparedLift, out Vector4 preparedGamma, out Vector4 preparedGain);
            _lutMaterial.SetVector(PropertyIds.Lift, preparedLift); _lutMaterial.SetVector(PropertyIds.Gamma, preparedGamma); _lutMaterial.SetVector(PropertyIds.Gain, preparedGain);
            Vector4 shadow = _shadows.shadows.value, mid = _shadows.midtones.value, high = _shadows.highlights.value;
            CommonScreenColorPreparation.PrepareShadowsMidtonesHighlights(shadow, mid, high,
                out Vector4 preparedShadow, out Vector4 preparedMid, out Vector4 preparedHigh);
            _lutMaterial.SetVector(PropertyIds.Shadows, preparedShadow); _lutMaterial.SetVector(PropertyIds.Midtones, preparedMid); _lutMaterial.SetVector(PropertyIds.Highlights, preparedHigh);
            _lutMaterial.SetVector(PropertyIds.ShaHiLimits, new Vector4(_shadows.shadowsStart.value, _shadows.shadowsEnd.value,
                _shadows.highlightsStart.value, _shadows.highlightsEnd.value));
            Vector4 splitShadow = _split.shadows.value, splitHighlight = _split.highlights.value;
            CommonScreenColorPreparation.PrepareSplitToning(splitShadow, splitHighlight, _split.balance.value,
                out Vector4 preparedSplitShadow, out Vector4 preparedSplitHighlight);
            _lutMaterial.SetVector(PropertyIds.SplitShadows, preparedSplitShadow); _lutMaterial.SetVector(PropertyIds.SplitHighlights, preparedSplitHighlight);
            BindCurve(PropertyIds.CurveMaster, _curves.master.value.GetTexture());
            BindCurve(PropertyIds.CurveRed, _curves.red.value.GetTexture());
            BindCurve(PropertyIds.CurveGreen, _curves.green.value.GetTexture());
            BindCurve(PropertyIds.CurveBlue, _curves.blue.value.GetTexture());
            BindCurve(PropertyIds.CurveHueVsHue, _curves.hueVsHue.value.GetTexture());
            BindCurve(PropertyIds.CurveHueVsSat, _curves.hueVsSat.value.GetTexture());
            BindCurve(PropertyIds.CurveSatVsSat, _curves.satVsSat.value.GetTexture());
            BindCurve(PropertyIds.CurveLumVsSat, _curves.lumVsSat.value.GetTexture());
            _lutMaterial.SetVector(PropertyIds.Lut_Params, new Vector4(LutSize, 0.5f / (LutSize * LutSize), 0.5f / LutSize, (float)LutSize / (LutSize - 1)));
        }

        private void BindCurve(int property, Texture2D texture)
        {
            _lutMaterial.SetTexture(property, texture);
        }

        private void PrepareLut(RenderGraph graph, TextureHandle handle)
        {
            bool changed = !_lutValid;
            for (int i = 0; i < 7; i++)
            {
                float value = i < 4 ? (On(2006) ? V(2006, i) : 0) : (On(2006) ? V(2007, i - 4) : 1);
                if (_lastColor[i] != value) { changed = true; _lastColor[i] = value; }
            }
            if (!changed) return;
            _lutMaterial.SetVector(PropertyIds.HueSatCon, new Vector4(_lastColor[2] / 360, _lastColor[3] / 100 + 1, _lastColor[1] / 100 + 1, 0));
            _lutMaterial.SetColor(PropertyIds.ColorFilter, new Color(_lastColor[4], _lastColor[5], _lastColor[6], 1).linear);
            _blit.Add(graph, default, handle, _lutMaterial, 0, "Ifce.Common.Lut");
            _lutValid = true;
        }

        private TextureHandle Bloom(RenderGraph graph, TextureHandle source, RenderTextureDescriptor descriptor, CommonScreenFrameSettings settings)
        {
            if (_bloom == null)
            {
                _bloom = Copy(_data.shaders.bloomPS, "Hidden/Universal Render Pipeline/Bloom", 4);
                _bloomAlpha = new LocalKeyword(_bloom.shader, "_ENABLE_ALPHA_OUTPUT");
                for (int i = 0; i < 6; i++) _upsample[i] = new Material(_bloom);
                _gaussian = new CommonScreenGaussianDraw();
                _bloomDraw = (Action<PP.BloomPassData, UnsafeGraphContext>)ExecuteBloom;
            }
            for (int pass = 0; pass < 4; pass++)
                if (!CommonScreenVariantPolicy.SupportsBloom(pass, settings.AlphaOutput))
                    throw new InvalidOperationException("Bloom像素变体不支持原版alpha输入");
            _bloom.SetKeyword(ref _bloomAlpha, settings.AlphaOutput);
            for (int i = 0; i < 6; i++) _upsample[i].SetKeyword(ref _bloomAlpha, settings.AlphaOutput);
            int width = Math.Max(1, descriptor.width >> 1), height = Math.Max(1, descriptor.height >> 1);
            int count = Math.Clamp((int)Math.Floor((float)Math.Log(Math.Max(width, height), 2) - 1), 1, 6);
            float threshold = Mathf.GammaToLinearSpace(V(2008, 1));
            var parameters = new Vector4(0.05f + 0.9f * V(2008, 2), V(2008, 3), threshold, threshold * 0.5f);
            _bloom.SetVector(PropertyIds.Params, parameters);
            for (int i = 0; i < 6; i++) _upsample[i].SetVector(PropertyIds.Params, parameters);
            descriptor.msaaSamples = 1; descriptor.depthBufferBits = 0;
            for (int i = 0; i < count; i++)
            {
                descriptor.width = width; descriptor.height = height;
                _down[i] = UniversalRenderer.CreateRenderGraphTexture(graph, descriptor, "Ifce.Common.BloomDown", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                _up[i] = UniversalRenderer.CreateRenderGraphTexture(graph, descriptor, "Ifce.Common.BloomUp", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                _nativeDown[i] = _down[i]; _nativeUp[i] = _up[i];
                width = Math.Max(1, width >> 1); height = Math.Max(1, height >> 1);
            }
            var builder = graph.AddUnsafePass<PP.BloomPassData>("Ifce.Common.Bloom", out var data, "CommonScreenRenderGraph.cs", 0);
            try
            {
                data.mipCount = count; data.material = _bloom; data.upsampleMaterials = _upsample;
                data.sourceTexture = source; data.bloomMipUp = _nativeUp; data.bloomMipDown = _nativeDown;
                var use = builder.Cast<IBaseRenderGraphBuilder>(); use.UseTexture(ref source, AccessFlags.Read);
                for (int i = 0; i < count; i++) { use.UseTexture(ref _down[i], AccessFlags.ReadWrite); use.UseTexture(ref _up[i], AccessFlags.ReadWrite); }
                use.AllowPassCulling(false);
                builder.SetRenderFunc(_bloomDraw);
            }
            finally { builder.Cast<Il2CppSystem.IDisposable>().Dispose(); }
            return count == 1 ? _down[0] : _up[0];
        }

        private void ExecuteBloom(PP.BloomPassData data, UnsafeGraphContext context)
        {
            if (_disposed || _bloomFailed) return;
            var executor = _gaussian;
            if (executor == null || executor.Cancelled) return;
            try { executor.Execute(data, context); }
            catch (Exception error)
            {
                if (_disposed || executor.Cancelled) return;
                _bloomFailed = true;
                string message = error.Message ?? "unknown";
                if (message.Length > 512) message = message.Substring(0, 512);
                ChartExtMod.Log.Error("[ChartExt] Owned Bloom execution failed: " +
                    System.Text.Json.JsonSerializer.Serialize(executor.Describe()) + " " + message);
                ScreenResourceNotice.Report("Bloom执行失败；已停用本谱Bloom并阻止重复提交");
            }
        }

        private void Vignette(UniversalCameraData camera)
        {
            bool active = On(2000);
            _uber.SetVector(PropertyIds.Vignette_Params1, active ? new Vector4(V(2001, 0), V(2001, 1), V(2001, 2),
                V(2003, 0) == 1 ? camera.cameraTargetDescriptor.width / (float)camera.cameraTargetDescriptor.height : 1) : new Vector4(0, 0, 0, 1));
            _uber.SetVector(PropertyIds.Vignette_Params2, active ? new Vector4(V(2002, 0), V(2002, 1), V(2000, 0) * 3, V(2000, 1) * 5)
                : new Vector4(0.5f, 0.5f, 0, 1));
        }

        private bool Grain(UniversalCameraData camera)
        {
            Keyword("_FILM_GRAIN", false);
            if (!On(2004) || V(2004, 0) <= 0) return false;
            Texture texture = null;
            int preset = (int)V(2005, 0);
            if (preset == 10)
            { if (!_resources.Images.TryGet("common.filmgrain", out texture)) return false; }
            else
            {
                var textures = _data.textures?.filmGrainTex;
                if (textures == null || preset < 0 || preset >= textures.Length || textures[preset] == null)
                { FailUnit("FilmGrain纹理预设缺失：" + preset); return false; }
                texture = textures[preset];
            }
            float x, y;
            var saved = UnityEngine.Random.state;
            try { UnityEngine.Random.InitState(Time.frameCount); x = UnityEngine.Random.value; y = UnityEngine.Random.value; }
            finally { UnityEngine.Random.state = saved; }
            _uber.SetTexture(PropertyIds.Grain_Texture, texture);
            _uber.SetVector(PropertyIds.Grain_Params, new Vector4(V(2004, 0) * 4, V(2004, 1), 0, 0));
            _uber.SetVector(PropertyIds.Grain_TilingParams, new Vector4(camera.cameraTargetDescriptor.width / (float)texture.width,
                camera.cameraTargetDescriptor.height / (float)texture.height, x, y));
            Keyword("_FILM_GRAIN", true);
            return true;
        }

        private bool _grainWarning;
        private void FailUnit(string reason) { if (!_grainWarning) { _grainWarning = true; ScreenResourceNotice.Report(reason); } }

        internal bool TryRecord(RenderGraph graph, ContextContainer frameData, UniversalCameraData camera, TextureHandle source, out TextureHandle output)
        {
            output = default;
            if (_disposed || _failed || !_timeline.CommonActive) return false;
            try
            {
                if (_verification == null)
                {
                    string root = PluginEnvironment.GameRoot;
                    CancellationToken token = _cancel.Token;
                    _verification = Task.Run(() => SpecialScreenBundleVerifier.VerifyCommon(root, token));
                    return false;
                }
                if (!_verification.IsCompleted) return false;
                string verificationError = _verification.GetAwaiter().GetResult();
                if (verificationError != null) throw new InvalidOperationException(verificationError);
                var descriptor = camera.cameraTargetDescriptor;
                if (camera.camera.stereoEnabled || camera.isHDROutputActive || descriptor.dimension != TextureDimension.Tex2D)
                    throw new InvalidOperationException("当前HDR输出/XR/非2D分支尚未验收");
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
                    throw new InvalidOperationException("公共变体表尚未验证当前图形后端：" + SystemInfo.graphicsDeviceType);
                if (!string.Equals(BuildProfile.Current.GameAssemblyHash, CommonScreenVariantPolicy.GameAssemblySha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("公共变体表与当前游戏版本不匹配");
                var postProcessing = frameData.Get<UniversalPostProcessingData>();
                var settings = new CommonScreenFrameSettings(camera.isAlphaOutputEnabled, postProcessing.useFastSRGBLinearConversion);
                bool wantsBloom = !_bloomFailed && On(2008) && V(2008, 0) > 0;
                int requestedMask = settings.Mask(wantsBloom, On(2004) && V(2004, 0) > 0);
                if (!VariantReady(settings, requestedMask)) return false;
                if (!_initialized) Initialize();
                Keyword("_USE_FAST_SRGB_LINEAR_CONVERSION", settings.FastSrgb);
                TextureHandle lut = graph.ImportTexture(_lutHandle);
                PrepareLut(graph, lut);
                Vignette(camera); bool grainActive = Grain(camera);
                Keyword("_BLOOM_LQ", false); Keyword("_BLOOM_HQ", false);
                Keyword("_BLOOM_LQ_DIRT", false); Keyword("_BLOOM_HQ_DIRT", false);
                Keyword("_TONEMAP_ACES", false); Keyword("_TONEMAP_NEUTRAL", false);
                Keyword("_HDR_GRADING", false); Keyword("_LINEAR_TO_SRGB_CONVERSION", false);
                TextureHandle bloom = default;
                if (wantsBloom)
                {
                    try { bloom = Bloom(graph, source, descriptor, settings); }
                    catch (Exception error) { _bloomFailed = true; ScreenResourceNotice.Report("common.bloom / " + error.Message); }
                }
                if (bloom.IsValid())
                {
                    Color tint = new Color(V(2009, 0), V(2009, 1), V(2009, 2), 1).linear;
                    float luminance = ColorUtils.Luminance(ref tint);
                    if (luminance > 0) tint /= luminance; else tint = Color.white;
                    _uber.SetVector(PropertyIds.Bloom_Params, new Vector4(V(2008, 0), tint.r, tint.g, tint.b));
                    Keyword("_BLOOM_LQ", true);
                }
                if (!VariantReady(settings, settings.Mask(bloom.IsValid(), grainActive))) return false;
                descriptor.depthBufferBits = 0; descriptor.msaaSamples = 1;
                output = UniversalRenderer.CreateRenderGraphTexture(graph, descriptor, "Ifce.Common.Output", false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                var builder = graph.AddRasterRenderPass<PP.UberPostPassData>("Ifce.Common.Uber", out var data, "CommonScreenRenderGraph.cs", 0);
                try
                {
                    data.sourceTexture = source; data.destinationTexture = output; data.lutTexture = lut; data.bloomTexture = bloom;
                    data.lutParams = new Vector4(1f / (LutSize * LutSize), 1f / LutSize, LutSize - 1, On(2006) ? Mathf.Pow(2, V(2006, 0)) : 1);
                    data.userLutTexture = default; data.userLutParams = Vector4.zero;
                    data.material = _uber; data.cameraData = camera;
                    data.toneMappingMode = TonemappingMode.None; data.isHdrGrading = false; data.enableAlphaOutput = settings.AlphaOutput; data.hasFinalPass = true;
                    var use = builder.Cast<IBaseRenderGraphBuilder>();
                    use.UseTexture(ref source, AccessFlags.Read); use.UseTexture(ref lut, AccessFlags.Read);
                    if (bloom.IsValid()) use.UseTexture(ref bloom, AccessFlags.Read);
                    use.AllowPassCulling(false);
                    builder.Cast<IRenderAttachmentRenderGraphBuilder>().SetRenderAttachment(output, 0, AccessFlags.Write);
                    builder.SetRenderFunc(_uberDraw);
                }
                finally { builder.Cast<Il2CppSystem.IDisposable>().Dispose(); }
                return true;
            }
            catch (Exception error)
            {
                _failed = true; ScreenResourceNotice.Report("common.* / " + error.Message);
                return false;
            }
        }

        private bool VariantReady(CommonScreenFrameSettings settings, int mask)
        {
            bool supported = CommonScreenVariantPolicy.SupportsUber(mask);
            if (!supported && (_unsupportedMasks & (1 << mask)) == 0)
            {
                _unsupportedMasks |= 1 << mask;
                ScreenResourceNotice.Report("common.* / 未编译像素变体 mask=" + mask +
                    " alpha=" + settings.AlphaOutput + " fastSRGB=" + settings.FastSrgb + "；保留原版画面");
            }
            return supported;
        }

        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            _gaussian?.Dispose(); _gaussian = null; _bloomDraw = null;
            _cancel.Cancel(); _cancel.Dispose();
            Release(() => _lutHandle?.Release()); _lutHandle = null;
            if (_lut != null) { Release(() => _lut.Release()); Release(() => UnityEngine.Object.Destroy(_lut)); _lut = null; }
            if (_curves != null) Release(() => _curves.Release());
            foreach (var material in _upsample) if (material != null) Release(() => UnityEngine.Object.Destroy(material));
            foreach (var item in new UnityEngine.Object[] { _uber, _bloom, _lutMaterial, _curves, _white, _mixer, _lift, _shadows, _split })
                if (item != null) Release(() => UnityEngine.Object.Destroy(item));
        }

        private static void Release(Action action)
        {
            try { action(); }
            catch (Exception error) { ChartExtMod.Log.Error("[ChartExt] Common effect resource release failed: " + error.Message); }
        }
    }
}
