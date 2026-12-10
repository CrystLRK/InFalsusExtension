using System;
using System.IO;
using System.Runtime.InteropServices;
using HarmonyLib;
using InFalsusChartExt.CustomSong.Assets;
using UnityEngine;
#if MELONLOADER
using C2D = Il2Cppifapp.Game.UI.Common.Constrained2D;
using C2DAlignment = Il2Cppifapp.Game.UI.Common.Constrained2DAlignment;
#elif BEPINEX
using C2D = ifapp.Game.UI.Common.Constrained2D;
using C2DAlignment = ifapp.Game.UI.Common.Constrained2DAlignment;
#endif

namespace InFalsusChartExt
{
    /// <summary>
    /// 游戏内谱面背景的自定义贴图：把与谱面同级的 <c>background.png</c>
    /// （或 <c>&lt;谱名&gt;.background.png</c>；再退到 <c>InFalsusChartExt\background.png</c> 全局文件）
    /// 应用到谱面背景材质上。
    ///
    /// 挂点：<c>GenericGameplayBackground._o(Material)</c> —— 游戏把谱面背景材质
    /// 应用到背景 Quad 的地方；postfix 里把主纹理换成自定义贴图（mainTexture/_BaseMap/_MainTex
    /// 都挂一遍，属性不存在时静默跳过），主色恢复白色。
    /// </summary>
    internal static class BackgroundSkin
    {

        private static readonly int OutputQuadOffset =
            NativeLayoutCatalog.Background.OutputQuad;
        private static readonly int ConstrainedMaterialOffset =
            NativeLayoutCatalog.Background.ConstrainedMaterial;

        private static IntPtr _lastMaterial;
        private static IntPtr _lastMaterialViewPtr;
        private static Material _lastMaterialView;
        private static string _appliedPath;
        private static long _appliedStamp = -1;
        private static string _loggedMissingFor;
        private static int _hookLogs;
        private static string _lastPath;
        private static long _lastStamp = -1;
        private static Texture2D _texture;
        private static Material _nativeMaterial;
        private static VideoBackgroundRuntime _video;
        internal static VideoBackgroundRuntime CurrentReplayVideo =>
            _video != null && _video.Matches(_resolvedBackgroundPath) ? _video : null;
        private static bool _nativeMaterialIsVideo;
        private static int _videoAttemptGeneration = -1;
        private static string _videoAttemptPath;
        private static C2D _videoFallbackOwner;
        private static Texture _baseTexture;
        private static IntPtr _baseMaterial;
        private static Color _baseColor = Color.white;
        private static bool _baseColorCaptured;
        private static IntPtr _nativeOriginalMaterial;
        private static C2D _nativeMaterialOwner;
        private static int _findAttempts;
        private static int _nextFindFrame;
        private static int _findExhaustedGeneration = -1;
        private static int _resolvedBackgroundGeneration = -1;
        private static string _resolvedBackgroundKey;
        private static string _resolvedBackgroundPath;
        private static bool _backgroundPathResolved;
        private static int _nextVideoOwnerProbe;
        private static int _logs;
        private static int _errors;
        private static C2D _fitOwner;
        private static Vector2 _fitOriginalSize;
        private static Vector2 _fitOriginalAnchor;
        private static C2DAlignment _fitOriginalAlignment;
        private static string _fitPath;
        private static float _fitWidth;
        private static float _fitHeight;

        internal static void Reload()
        {
            if (_nativeMaterialIsVideo && HasAttachedNativeMaterial())
            {
                string path = FindBackgroundFile(ChartExtState.LastChartName);
                if (IsVideoPath(path))
                {
                    EndVideo();
                    BackgroundNativeHook.ResetForChartSwitch();
                    ResetFindState();
                    BeginVideo(path);
                    return;
                }
            }
            RestoreAppliedBackground();
            ReleaseCustomTexture();
            ResetFindState();
            _lastPath = null;
            _lastStamp = -1;
            _baseTexture = null;
            _baseMaterial = IntPtr.Zero;
            _baseColor = Color.white;
            _baseColorCaptured = false;
            _lastMaterial = IntPtr.Zero;
            _lastMaterialViewPtr = IntPtr.Zero;
            _lastMaterialView = null;
        }

        internal static void DisposeForSceneUnload()
        {
            RestoreAppliedBackground();
            ReleaseCustomTexture();
            _lastMaterial = IntPtr.Zero;
            _lastMaterialViewPtr = IntPtr.Zero;
            _lastMaterialView = null;
            _baseTexture = null;
            _baseMaterial = IntPtr.Zero;
            _baseColor = Color.white;
            _baseColorCaptured = false;
            _lastPath = null;
            _lastStamp = -1;
            ResetFindState();
        }

        private static void ResetFindState()
        {
            _findAttempts = 0;
            _nextFindFrame = 0;
            _findExhaustedGeneration = -1;
            _resolvedBackgroundGeneration = -1;
            _resolvedBackgroundKey = null;
            _resolvedBackgroundPath = null;
            _backgroundPathResolved = false;
            _nextVideoOwnerProbe = 0;
            _videoAttemptGeneration = -1;
            _videoAttemptPath = null;
        }

        // Read-only texture source for a separately owned special-scene background instance.
        internal static Texture ScreenSourceTexture
        {
            get
            {
                if (_resolvedBackgroundGeneration != ChartExtState.ChartGeneration ||
                    !string.Equals(_resolvedBackgroundKey, ChartExtState.LastChartName, StringComparison.Ordinal)) return null;
                if (IsVideoPath(_resolvedBackgroundPath))
                    return _video?.PublishedTexture;
                return _texture != null ? _texture : _baseTexture;
            }
        }

        internal static string CurrentFile
        {
            get
            {
                try { return FindBackgroundFile(ChartExtState.LastChartName); }
                catch { return null; }
            }
        }

        internal static void Apply(Material materialIn)
        {
            if (!BuildProfile.Supports(NativeCapability.Background))
                return;
            try
            {
                if (BackgroundNativeHook.Installed) return;
                Material material = materialIn;
                if (material == null || material.Pointer == IntPtr.Zero) return;
                if (string.IsNullOrEmpty(
                        ResolveBackgroundPath(
                            ChartExtState.ChartGeneration,
                            ChartExtState.LastChartName)))
                    return;
                _lastMaterial = material.Pointer;
                if (_hookLogs < 3)
                {
                    _hookLogs++;
                    ChartExtMod.Log.Msg($"[ChartExt] background hook fired: material=0x{material.Pointer.ToInt64():X} " +
                                        $"key='{ChartExtState.LastChartName}'");
                }
                TryApply(material);
            }
            catch (Exception e)
            {
                if (_errors < 10) { _errors++; ChartExtMod.Log.Error("[ChartExt] background apply failed: " + e); }
            }
        }

        /// <summary>每帧兜底：背景材质可能在谱面解析（LastChartName 就绪）之前就设置好，
        /// 或切谱后材质被替换；这里用最近的材质重试解析+应用，保证最终一定生效。</summary>
        internal static void Tick()
        {
            if (!BuildProfile.Supports(NativeCapability.Background))
                return;
            int generation = ChartExtState.ChartGeneration;
            string chartKey = ChartExtState.LastChartName;
            string backgroundPath =
                ResolveBackgroundPath(generation, chartKey);
            if (_video != null && !_video.Matches(backgroundPath))
                RestoreAppliedBackground();
            if (string.IsNullOrEmpty(backgroundPath))
                return;
            if (IsVideoPath(backgroundPath))
            {
                TickVideo(backgroundPath);
                return;
            }
            if (BackgroundNativeHook.Installed)
            {
                // A successful _LIA clone is already the active background
                // material, even when it is attached to a native background
                // effect rather than GenericGameplayBackground. Scanning
                // again here would re-apply the video texture to unrelated
                // output materials every frame.
                if (_nativeMaterial != null &&
                    _nativeMaterial.Pointer != IntPtr.Zero)
                {
                    EnsureNativePngFit(backgroundPath);
                    return;
                }
                if (HasAttachedNativeMaterial())
                {
                    EnsureNativePngFit(backgroundPath);
                    return;
                }
                if (_lastMaterial == IntPtr.Zero)
                {
                    TryFindBackgroundMaterial();
                    return;
                }
                try
                {
                    var material = GetLastMaterialView();
                    if (material != null &&
                        material.Pointer != IntPtr.Zero)
                        TryApply(material);
                }
                catch { }
                return;
            }
            if (_lastMaterial == IntPtr.Zero)
            {
                // Custom-song routes do not always invoke GenericGameplayBackground._o.
                // Locate the already-existing background material instead.
                TryFindBackgroundMaterial();
                return;
            }
            try
            {
                Material material = GetLastMaterialView();
                if (material == null || material.Pointer == IntPtr.Zero) return;
                TryApply(material);
            }
            catch
            {
                // 材质可能已销毁
            }
        }

        /// <summary>
        /// Fallback for builds/routes where GenericGameplayBackground._o is not
        /// called (custom-song backgrounds currently take such a route). The song
        /// background material is the only renderer material carrying
        /// <c>_BlueNoiseMap</c>; find it once and feed it into the normal path.
        /// </summary>
        private static void TryFindBackgroundMaterial()
        {
            const int maxAttempts = 180;
            int generation = ChartExtState.ChartGeneration;
            if (_findAttempts >= maxAttempts)
            {
                if (_findExhaustedGeneration != generation)
                {
                    _findExhaustedGeneration = generation;
                    ChartExtMod.Log.Warning(
                        $"[ChartExt] background lookup exhausted after " +
                        $"{maxAttempts} attempts; chart={generation}");
                }
                return;
            }
            int frame = Time.frameCount;
            if (frame < _nextFindFrame) return;
            int backoff = _findAttempts < 10
                ? 1
                : _findAttempts < 30 ? 3 : 6;
            _nextFindFrame = frame + backoff;
            _findAttempts++;
            try
            {
                // Preferred source: the gameplay background component itself.
                // _o(Material) is not invoked on every route (notably custom
                // songs), but the component and its output quad are present.
                try
                {
                    IFCEGenericGameplayBackground[] components =
                        UnityEngine.Object.FindObjectsOfType<IFCEGenericGameplayBackground>();
                    if (components != null && components.Length > 0)
                    {
                        IFCEGenericGameplayBackground component = components[0];
                        if (component != null && component.Pointer != IntPtr.Zero)
                        {
                            IntPtr quadPtr = Marshal.ReadIntPtr(
                                component.Pointer + OutputQuadOffset);
                            if (quadPtr != IntPtr.Zero)
                            {
                                IntPtr materialPtr = Marshal.ReadIntPtr(
                                    quadPtr + ConstrainedMaterialOffset);
                                if (materialPtr != IntPtr.Zero)
                                {
                                    var material = new Material(materialPtr);
                                    _lastMaterial = material.Pointer;
                                    ChartExtMod.Log.Msg(
                                        "[ChartExt] background component: material='" +
                                        material.name + "' shader='" +
                                        (material.shader != null ? material.shader.name : "?") + "'");
                                    TryApply(material);
                                    return;
                                }
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    if (_errors < 10)
                    {
                        _errors++;
                        ChartExtMod.Log.Warning(
                            "[ChartExt] background component probe failed: " + e.Message);
                    }
                }

                // Constrained2D is the actual quad used by both the generic
                // background and the per-song background effects. Its material
                // is cached at +0x150 (the _H property). The proxy type is not
                // generated by Il2CppInterop, so identify it by native class name.
                try
                {
                    MonoBehaviour[] behaviours =
                        UnityEngine.Object.FindObjectsOfType<MonoBehaviour>();
                    if (behaviours != null)
                    {
                        for (int i = 0; i < behaviours.Length; i++)
                        {
                            MonoBehaviour quad = behaviours[i];
                            if (quad == null || quad.Pointer == IntPtr.Zero)
                                continue;
                            IntPtr klass = Il2CppInterop.Runtime.IL2CPP
                                .il2cpp_object_get_class(quad.Pointer);
                            string className = Marshal.PtrToStringAnsi(
                                Il2CppInterop.Runtime.IL2CPP.il2cpp_class_get_name(klass));
                            if (className != "Constrained2D") continue;
                            IntPtr materialPtr = Marshal.ReadIntPtr(
                                quad.Pointer + ConstrainedMaterialOffset);
                            if (materialPtr == IntPtr.Zero) continue;
                            var material = new Material(materialPtr);
                            string materialName = material.name ?? string.Empty;
                            if (!material.HasProperty("_BlueNoiseMap") &&
                                !materialName.EndsWith("BGMaterial", StringComparison.OrdinalIgnoreCase))
                                continue;
                            _lastMaterial = material.Pointer;
                            ChartExtMod.Log.Msg(
                                "[ChartExt] background quad: go='" +
                                quad.gameObject.name + "' material='" + materialName +
                                "' shader='" +
                                (material.shader != null ? material.shader.name : "?") + "'");
                            TryApply(material);
                            return;
                        }
                    }
                }
                catch (Exception e)
                {
                    if (_errors < 10)
                    {
                        _errors++;
                        ChartExtMod.Log.Warning(
                            "[ChartExt] background quad probe failed: " + e.Message);
                    }
                }

                // Last-resort structural probe: walk only objects whose names look
                // like gameplay background objects and inspect their native
                // component classes. This covers routes where the proxy type or
                // Renderer lookup is unavailable.
                try
                {
                    GameObject[] objects = UnityEngine.Object.FindObjectsOfType<GameObject>();
                    if (objects != null)
                    {
                        for (int i = 0; i < objects.Length; i++)
                        {
                            GameObject go = objects[i];
                            if (go == null || go.Pointer == IntPtr.Zero) continue;
                            string goName = go.name ?? string.Empty;
                            bool nameHint =
                                goName.IndexOf("Background", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                goName.IndexOf("Backdrop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                goName.IndexOf("GameplayBG", StringComparison.OrdinalIgnoreCase) >= 0;
                            if (!nameHint) continue;
                            Component[] components = go.GetComponents<Component>();
                            if (components == null) continue;
                            for (int c = 0; c < components.Length; c++)
                            {
                                Component component = components[c];
                                if (component == null || component.Pointer == IntPtr.Zero)
                                    continue;
                                string className = NativeClassName(component);
                                IntPtr quadPtr = IntPtr.Zero;
                                if (className == "Constrained2D")
                                    quadPtr = component.Pointer;
                                else if (!string.IsNullOrEmpty(className) &&
                                         className.IndexOf("GameplayBackground",
                                             StringComparison.OrdinalIgnoreCase) >= 0)
                                    quadPtr = Marshal.ReadIntPtr(
                                        component.Pointer + OutputQuadOffset);
                                if (quadPtr == IntPtr.Zero) continue;
                                IntPtr materialPtr = Marshal.ReadIntPtr(
                                    quadPtr + ConstrainedMaterialOffset);
                                if (materialPtr == IntPtr.Zero) continue;
                                var material = new Material(materialPtr);
                                if (!LooksLikeGameplayBackground(material)) continue;
                                _lastMaterial = material.Pointer;
                                ChartExtMod.Log.Msg(
                                    "[ChartExt] background structural: go='" + goName +
                                    "' cls='" + className + "' material='" + material.name +
                                    "' shader='" +
                                    (material.shader != null ? material.shader.name : "?") + "'");
                                TryApply(material);
                                return;
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    if (_errors < 10)
                    {
                        _errors++;
                        ChartExtMod.Log.Warning(
                            "[ChartExt] background structural probe failed: " + e);
                    }
                }

                Renderer[] renderers =
                    UnityEngine.Object.FindObjectsOfType<Renderer>();
                if (renderers == null) return;
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer renderer = renderers[i];
                    if (renderer == null || renderer.Pointer == IntPtr.Zero)
                        continue;
                    Material material = renderer.sharedMaterial;
                    if (material == null || material.Pointer == IntPtr.Zero)
                        continue;
                    bool isBackground;
                    try
                    {
                        string materialName = material.name ?? string.Empty;
                        isBackground =
                            material.HasProperty("_BlueNoiseMap") ||
                            materialName.EndsWith("BGMaterial", StringComparison.OrdinalIgnoreCase);
                    }
                    catch
                    {
                        isBackground = false;
                    }
                    if (!isBackground) continue;
                    _lastMaterial = material.Pointer;
                    ChartExtMod.Log.Msg(
                        "[ChartExt] background fallback: renderer='" +
                        renderer.gameObject.name + "' material='" + material.name +
                        "' shader='" + (material.shader != null ? material.shader.name : "?") + "'");
                    TryApply(material);
                    return;
                }
            }
            catch (Exception e)
            {
                if (_errors < 10)
                {
                    _errors++;
                    ChartExtMod.Log.Error("[ChartExt] background fallback failed: " + e);
                }
            }
        }

        private static string NativeClassName(Component component)
        {
            try
            {
                if (component == null || component.Pointer == IntPtr.Zero)
                    return string.Empty;
                IntPtr klass = Il2CppInterop.Runtime.IL2CPP
                    .il2cpp_object_get_class(component.Pointer);
                if (klass == IntPtr.Zero) return string.Empty;
                return Marshal.PtrToStringAnsi(
                    Il2CppInterop.Runtime.IL2CPP.il2cpp_class_get_name(klass)) ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static bool LooksLikeGameplayBackground(Material material)
        {
            try
            {
                if (material == null || material.Pointer == IntPtr.Zero)
                    return false;
                if (material.HasProperty("_BlueNoiseMap")) return true;
                string name = material.name ?? string.Empty;
                if (name.Equals("background", StringComparison.OrdinalIgnoreCase) ||
                    name.EndsWith("BGMaterial", StringComparison.OrdinalIgnoreCase) ||
                    name.EndsWith(".background", StringComparison.OrdinalIgnoreCase))
                    return true;
                Texture main = material.mainTexture;
                int width = main != null && main.Pointer != IntPtr.Zero ? main.width : 0;
                return width >= 512 &&
                       (name.IndexOf("background", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        name.IndexOf("bg", StringComparison.OrdinalIgnoreCase) >= 0);
            }
            catch
            {
                return false;
            }
        }

        private static void TryApply(Material material)
        {
            if (!BuildProfile.Supports(NativeCapability.Background))
                return;
            if (_baseMaterial != material.Pointer ||
                (_baseTexture == null && _texture == null))
            {
                _baseMaterial = material.Pointer;
                Texture observed = material.mainTexture;
                // Do not replace the cached source with our own cloned texture.
                if (observed != _texture)
                    _baseTexture = observed;
                try
                {
                    _baseColor = material.color;
                    _baseColorCaptured = true;
                }
                catch { _baseColorCaptured = false; }
            }
            // The game may swap the background texture on a reused material.
            // Keep tracking the real texture while our shadow RT is not active.
            Texture currentMain = material.mainTexture;
            if (currentMain != null && currentMain.Pointer != IntPtr.Zero &&
                currentMain != _texture)
            {
                _baseTexture = currentMain;
                try
                {
                    _baseColor = material.color;
                    _baseColorCaptured = true;
                }
                catch { }
            }
            string path = FindBackgroundFile(ChartExtState.LastChartName);
            if (path == null)
            {
                string key = ChartExtState.LastChartName;
                if (!string.Equals(_loggedMissingFor, key, StringComparison.Ordinal))
                {
                    _loggedMissingFor = key;
                    ChartExtMod.Log.Msg($"[ChartExt] background: no file for key='{key}' " +
                                        $"(expected CustomCharts\\<song>\\background.png)");
                }
                return;
            }
            Texture customTexture = EnsureCustomTexture(path);
            if (customTexture == null) return;
            ApplyBaseTexture(material, customTexture);
            try { if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white); } catch { }
            try { material.color = Color.white; } catch { }
            if (_logs < 6)
            {
                _logs++;
                ChartExtMod.Log.Msg("[ChartExt] background applied to material " +
                                    $"0x{material.Pointer.ToInt64():X}");
            }
        }

        private static Texture EnsureCustomTexture(string path)
        {
            if (IsVideoPath(path)) return null;
            long stamp = File.GetLastWriteTimeUtc(path).Ticks;
            if (!string.Equals(path, _appliedPath, StringComparison.OrdinalIgnoreCase) ||
                stamp != _appliedStamp ||
                _texture == null || _texture.Pointer == IntPtr.Zero)
            {
                _lastPath = path;
                _lastStamp = stamp;
                ReleaseCustomTexture();
                byte[] data = File.ReadAllBytes(path);
                DecodedImage png = PngImage.Decode(data);
                Texture2D texture = null;
                try
                {
                    texture = new Texture2D(
                        png.Width, png.Height,
                        TextureFormat.RGBA32, false);
                    unsafe
                    {
                        fixed (byte* bytes = png.RgbaBottomUp)
                            texture.LoadRawTextureData(
                                (IntPtr)bytes,
                                png.RgbaBottomUp.Length);
                    }
                    texture.Apply(false, false);
                    _texture = texture;
                }
                catch
                {
                    try
                    {
                        if (texture != null &&
                            texture.Pointer != IntPtr.Zero)
                            UnityEngine.Object.Destroy(texture);
                    }
                    catch { }
                    throw;
                }
                _appliedPath = path;
                _appliedStamp = stamp;
                ChartExtMod.Log.Msg(
                    $"[ChartExt] background loaded: '{path}' ({texture.width}x{texture.height})");
            }
            return _texture;
        }

        private static void ReleaseCustomTexture()
        {
            if (_texture != null && _texture.Pointer != IntPtr.Zero)
            {
                try { UnityEngine.Object.Destroy(_texture); } catch { }
            }
            _texture = null;
            _appliedPath = null;
            _appliedStamp = -1;
        }

        private static void RestoreAppliedBackground()
        {
            EndVideo();
            RestoreNativeBackgroundFit();
            RestoreNativeMaterial();
            if (_baseMaterial != IntPtr.Zero &&
                _baseTexture != null &&
                _baseTexture.Pointer != IntPtr.Zero)
            {
                try
                {
                    var material = new Material(_baseMaterial);
                    ApplyBaseTexture(material, _baseTexture);
                    if (_baseColorCaptured)
                    {
                        try { material.color = _baseColor; } catch { }
                        try
                        {
                            if (material.HasProperty("_BaseColor"))
                                material.SetColor(
                                    "_BaseColor", _baseColor);
                        }
                        catch { }
                    }
                }
                catch { }
            }
            try
            {
                if (_nativeMaterial != null)
                    UnityEngine.Object.Destroy(_nativeMaterial);
            }
            catch { }
            _nativeMaterial = null;
            _nativeMaterialIsVideo = false;
            _videoFallbackOwner = null;
            _nativeOriginalMaterial = IntPtr.Zero;
            _nativeMaterialOwner = null;
            _baseMaterial = IntPtr.Zero;
            _baseTexture = null;
            _baseColor = Color.white;
            _baseColorCaptured = false;
        }

        private static void RestoreNativeMaterial()
        {
            if (_nativeMaterial == null ||
                _nativeMaterial.Pointer == IntPtr.Zero ||
                _nativeOriginalMaterial == IntPtr.Zero)
                return;
            try
            {
                IntPtr clone = _nativeMaterial.Pointer;
                if (_videoFallbackOwner != null)
                {
                    var current = _videoFallbackOwner._H;
                    if (current != null && (current.Pointer == clone || current.Pointer == _nativeOriginalMaterial))
                        _videoFallbackOwner._irA(new Material(_nativeOriginalMaterial), true);
                    return;
                }
                if (TryFindNativeMaterialOwner(
                        clone, out IntPtr owner) &&
                    Marshal.ReadIntPtr(
                        owner + ConstrainedMaterialOffset) == clone)
                {
                    Marshal.WriteIntPtr(
                        owner + ConstrainedMaterialOffset,
                        _nativeOriginalMaterial);
                }
            }
            catch { }
            _nativeMaterialOwner = null;
        }

        private static bool IsVideoPath(string path) =>
            path?.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) == true;

        private static void BeginVideo(string path)
        {
            int generation = ChartExtState.ChartGeneration;
            if (_videoAttemptGeneration == generation &&
                string.Equals(_videoAttemptPath, path, StringComparison.OrdinalIgnoreCase))
                return;
            _videoAttemptGeneration = generation;
            _videoAttemptPath = path;
            _video = VideoBackgroundRuntime.TryPrepare(path);
        }

        private static void TickVideo(string path)
        {
            BeginVideo(path);
            var video = _video;
            if (video == null) return;
            try
            {
                string failure = video.Failure;
                if (failure != null)
                    throw new InvalidOperationException(failure);
                if (video.PublishedTexture != null)
                    return;
                if (video.TimedOut)
                    throw new TimeoutException("no decoded frame or owned background quad");
                if (Time.frameCount < _nextVideoOwnerProbe ||
                    !video.TryGetFrame(out var frame, out float width, out float height))
                    return;
                _nextVideoOwnerProbe = Time.frameCount + 15;
                if (!_nativeMaterialIsVideo)
                {
                    TryAttachVideoFallback(video);
                    return;
                }
                if (_nativeMaterial == null ||
                    !TryFindNativeMaterialOwner(_nativeMaterial.Pointer, out IntPtr owner) ||
                    !ApplyNativeFit(owner, path, width, height))
                    return;

                _nativeMaterial.mainTexture = frame;
                if (_nativeMaterial.HasProperty("_BaseColor"))
                    _nativeMaterial.SetColor("_BaseColor", Color.white);
                _nativeMaterial.color = Color.white;
                video.PublishedTexture = frame;
                if (_logs++ < 6)
                    ChartExtMod.Log.Msg($"[ChartExt] background video fitted: {width:g}x{height:g}");
            }
            catch (Exception error)
            {
                if (_errors++ < 10)
                    ChartExtMod.Log.Warning("[ChartExt] background video fell back: " + error.Message);
                EndVideo();
            }
        }

        private static void TryAttachVideoFallback(VideoBackgroundRuntime video)
        {
            var track = Il2Cppifapp.Game.Scenes.Game.Track._a;
            if (track == null) return;
            int sceneHandle = track.gameObject.scene.handle;
            C2D owner = null;
            foreach (var background in UnityEngine.Object.FindObjectsOfType<IFCEGenericGameplayBackground>())
            {
                if (background == null || background.gameObject.scene.handle != sceneHandle ||
                    !background.gameObject.activeInHierarchy ||
                    background.transform.root.name == "Ifce.SpecialScreen.Background")
                    continue;
                var quad = background.outputQuad;
                if (quad == null || quad._H == null)
                    continue;
                if (owner != null) return;
                owner = quad;
            }
            if (owner == null || CloneNativeBackground(owner._H.Pointer, null, video) == IntPtr.Zero)
                return;
            _videoFallbackOwner = owner;
            owner._irA(_nativeMaterial, true);
            _nextVideoOwnerProbe = Time.frameCount + 1;
        }

        private static void EndVideo()
        {
            var video = _video;
            _video = null;
            _nextVideoOwnerProbe = 0;
            if (video == null) return;
            try
            {
                if (_nativeMaterialIsVideo)
                {
                    RestoreNativeBackgroundFit();
                    if (_nativeMaterial != null && _nativeOriginalMaterial != IntPtr.Zero)
                        _nativeMaterial.CopyPropertiesFromMaterial(new Material(_nativeOriginalMaterial));
                }
            }
            catch (Exception error)
            {
                RestoreNativeMaterial();
                if (_errors++ < 10)
                    ChartExtMod.Log.Warning("[ChartExt] background video restore failed: " + error.Message);
            }
            finally { video.Dispose(); }
        }

        private static void EnsureNativePngFit(string path)
        {
            if (string.IsNullOrEmpty(path) ||
                !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                _texture == null || _nativeMaterial == null)
                return;
            try
            {
                if (TryFindNativeMaterialOwner(_nativeMaterial.Pointer, out IntPtr owner))
                    ApplyNativeFit(owner, path, _texture.width, _texture.height);
            }
            catch (Exception error)
            {
                RestoreNativeBackgroundFit();
                if (_errors++ < 10)
                    ChartExtMod.Log.Warning("[ChartExt] background PNG fit failed: " + error.Message);
            }
        }

        private static bool ApplyNativeFit(IntPtr owner, string path, float width, float height)
        {
            if (owner == IntPtr.Zero || width <= 0f || height <= 0f)
                return false;
            if (_fitOwner != null && _fitOwner.Pointer == owner &&
                string.Equals(_fitPath, path, StringComparison.OrdinalIgnoreCase) &&
                _fitWidth == width && _fitHeight == height)
                return true;
            if (_fitOwner != null && _fitOwner.Pointer != owner)
                RestoreNativeBackgroundFit();

            var constrained = new C2D(owner);
            var transform = constrained.constrained2DTransform;
            Vector2 target = _fitOwner != null && _fitOwner.Pointer == owner ? _fitOriginalSize : transform.sizeInPixels;
            if (target.x <= 1f || target.y <= 1f)
                return false;
            float scale = Math.Max(target.x / width, target.y / height);
            if (!float.IsFinite(scale) || scale <= 0f)
                return false;
            if (_fitOwner == null || _fitOwner.Pointer != owner)
            {
                _fitOwner = constrained;
                _fitOriginalSize = target;
                _fitOriginalAnchor = transform.anchor;
                _fitOriginalAlignment = transform.parentAlignment;
            }
            constrained._YQA(new Vector2(width * scale, height * scale));
            constrained._yQA(new Vector2(0.5f, 1f));
            constrained._arA(C2DAlignment.Top);
            _fitPath = path;
            _fitWidth = width;
            _fitHeight = height;
            return true;
        }

        private static void RestoreNativeBackgroundFit()
        {
            var constrained = _fitOwner;
            try
            {
                if (constrained != null)
                {
                    constrained._YQA(_fitOriginalSize);
                    constrained._yQA(_fitOriginalAnchor);
                    constrained._arA(_fitOriginalAlignment);
                }
            }
            catch
            {
            }
            _fitOwner = null;
            _fitOriginalSize = default;
            _fitOriginalAnchor = default;
            _fitOriginalAlignment = default;
            _fitPath = null;
            _fitWidth = 0;
            _fitHeight = 0;
        }

        /// <summary>
        /// Called by the native background hook after the game has loaded its
        /// own gameplay background material. The clone keeps the exact shader and
        /// renderer parameters the original background expects.
        /// </summary>
        internal static IntPtr CloneNativeBackground(IntPtr gameMaterial, Texture texture, VideoBackgroundRuntime video)
        {
            if (gameMaterial == IntPtr.Zero ||
                (video == null && (texture == null || texture.Pointer == IntPtr.Zero)) ||
                (video != null && (!ReferenceEquals(video, _video) || !video.Matches(_resolvedBackgroundPath))))
                return IntPtr.Zero;
            IntPtr clone = IntPtr.Zero;
            Material material = null;
            try
            {
                RestoreNativeBackgroundFit();
                RestoreNativeMaterial();
                IntPtr materialClass = Il2CppInterop.Runtime.IL2CPP.GetIl2CppClass(
                    "UnityEngine.CoreModule.dll", "UnityEngine", "Material");
                if (materialClass == IntPtr.Zero) return IntPtr.Zero;
                Il2CppInterop.Runtime.IL2CPP.il2cpp_runtime_class_init(materialClass);
                IntPtr copyConstructor = FindMaterialCopyConstructor(materialClass);
                if (copyConstructor == IntPtr.Zero) return IntPtr.Zero;

                clone = Il2CppInterop.Runtime.IL2CPP.il2cpp_object_new(materialClass);
                if (clone == IntPtr.Zero) return IntPtr.Zero;
                bool copied = true;
                unsafe
                {
                    IntPtr* args = stackalloc IntPtr[1];
                    args[0] = gameMaterial;
                    IntPtr raised = IntPtr.Zero;
                    Il2CppInterop.Runtime.IL2CPP.il2cpp_runtime_invoke(
                        copyConstructor, clone, (void**)args, ref raised);
                    copied = raised == IntPtr.Zero;
                }
                if (!copied)
                {
                    try { UnityEngine.Object.Destroy(new Material(clone)); } catch { }
                    clone = IntPtr.Zero;
                    return IntPtr.Zero;
                }

                if (texture != null && !SetNativeMainTexture(
                        materialClass, clone, texture.Pointer, out string textureError))
                {
                    try { UnityEngine.Object.Destroy(new Material(clone)); } catch { }
                    if (_errors < 10)
                    {
                        _errors++;
                        ChartExtMod.Log.Error(
                            "[ChartExt] background native texture failed: " +
                            textureError);
                    }
                    return IntPtr.Zero;
                }

                material = new Material(clone);
                if (texture != null)
                {
                    try { if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white); } catch { }
                    try { material.color = Color.white; } catch { }
                }
                _nativeMaterial = material;
                _videoFallbackOwner = null;
                _nativeMaterialIsVideo = video != null;
                _nativeOriginalMaterial = gameMaterial;
                _nativeMaterialOwner = null;
                return clone;
            }
            catch (Exception e)
            {
                try
                {
                    if (material != null &&
                        material.Pointer != IntPtr.Zero)
                        UnityEngine.Object.Destroy(material);
                    else if (clone != IntPtr.Zero)
                        UnityEngine.Object.Destroy(new Material(clone));
                }
                catch { }
                _nativeMaterial = null;
                _nativeMaterialIsVideo = false;
                _nativeOriginalMaterial = IntPtr.Zero;
                _nativeMaterialOwner = null;
                if (_errors < 10)
                {
                    _errors++;
                    ChartExtMod.Log.Error("[ChartExt] background native clone failed: " + e);
                }
                return IntPtr.Zero;
            }
        }

        internal static bool HasAttachedNativeMaterial()
        {
            Material ours = _nativeMaterial;
            if (ours == null || ours.Pointer == IntPtr.Zero) return false;
            return TryFindNativeMaterialOwner(
                ours.Pointer, out _);
        }

        private static bool TryFindNativeMaterialOwner(
            IntPtr material, out IntPtr owner)
        {
            owner = IntPtr.Zero;
            if (material == IntPtr.Zero)
                return false;
            try
            {
                if (_nativeMaterialOwner != null &&
                    _nativeMaterialOwner._H?.Pointer == material)
                {
                    owner = _nativeMaterialOwner.Pointer;
                    return true;
                }
                MonoBehaviour[] behaviours =
                    UnityEngine.Object.FindObjectsOfType<
                        MonoBehaviour>(true);
                if (behaviours == null) return false;
                for (int i = 0; i < behaviours.Length; i++)
                {
                    MonoBehaviour component = behaviours[i];
                    if (component == null ||
                        component.Pointer == IntPtr.Zero)
                        continue;
                    if (!string.Equals(
                            NativeClassName(component),
                            "Constrained2D",
                            StringComparison.Ordinal))
                        continue;
                    if (Marshal.ReadIntPtr(
                            component.Pointer +
                            ConstrainedMaterialOffset) != material)
                        continue;
                    _nativeMaterialOwner = new C2D(component.Pointer);
                    owner = component.Pointer;
                    return true;
                }
            }
            catch
            {
            }
            _nativeMaterialOwner = null;
            return false;
        }

        private static bool SetNativeMainTexture(
            IntPtr materialClass,
            IntPtr material,
            IntPtr texture,
            out string reason)
        {
            reason = null;
            IntPtr setter = FindMaterialMethod(materialClass, "set_mainTexture", 1);
            if (setter == IntPtr.Zero)
            {
                reason = "Material.set_mainTexture was not found";
                return false;
            }
            unsafe
            {
                IntPtr* args = stackalloc IntPtr[1];
                args[0] = texture;
                IntPtr raised = IntPtr.Zero;
                Il2CppInterop.Runtime.IL2CPP.il2cpp_runtime_invoke(
                    setter, material, (void**)args, ref raised);
                if (raised != IntPtr.Zero)
                {
                    reason = "Material.set_mainTexture raised a managed exception";
                    return false;
                }
            }
            return true;
        }

        private static IntPtr FindMaterialCopyConstructor(IntPtr materialClass)
        {
            IntPtr method = FindMaterialMethod(materialClass, ".ctor", 1, "Material");
            return method;
        }

        private static IntPtr FindMaterialMethod(
            IntPtr materialClass,
            string wantedName,
            int parameterCount,
            string parameterTypeName = null)
        {
            IntPtr iterator = IntPtr.Zero;
            while (true)
            {
                IntPtr method = Il2CppInterop.Runtime.IL2CPP.il2cpp_class_get_methods(
                    materialClass, ref iterator);
                if (method == IntPtr.Zero) return IntPtr.Zero;
                string actualName = Marshal.PtrToStringAnsi(
                    Il2CppInterop.Runtime.IL2CPP.il2cpp_method_get_name(method));
                if (!string.Equals(actualName, wantedName, StringComparison.Ordinal))
                    continue;
                if (Il2CppInterop.Runtime.IL2CPP.il2cpp_method_get_param_count(method) !=
                    parameterCount)
                    continue;
                if (parameterTypeName == null) return method;
                IntPtr paramType =
                    Il2CppInterop.Runtime.IL2CPP.il2cpp_method_get_param(method, 0);
                IntPtr paramClass =
                    Il2CppInterop.Runtime.IL2CPP.il2cpp_class_from_type(paramType);
                string actualParameterType = paramClass == IntPtr.Zero
                    ? null
                    : Marshal.PtrToStringAnsi(
                        Il2CppInterop.Runtime.IL2CPP.il2cpp_class_get_name(paramClass));
                if (string.Equals(
                        actualParameterType, parameterTypeName,
                        StringComparison.Ordinal))
                    return method;
            }
        }

        internal static Texture NativeTextureForCurrentChart(out VideoBackgroundRuntime video)
        {
            video = null;
            try
            {
                string path = ResolveBackgroundPath(
                    ChartExtState.ChartGeneration,
                    ChartExtState.LastChartName);
                if (string.IsNullOrEmpty(path))
                    return null;
                if (!IsVideoPath(path))
                    return EnsureCustomTexture(path);
                if (_video != null && !_video.Matches(path))
                    RestoreAppliedBackground();
                if (_nativeMaterialIsVideo)
                    return null;
                BeginVideo(path);
                video = _video;
                return null;
            }
            catch (Exception e)
            {
                if (_errors < 10)
                {
                    _errors++;
                    ChartExtMod.Log.Error("[ChartExt] background texture prepare failed: " + e);
                }
                return null;
            }
        }

        private static void ApplyBaseTexture(Material material, Texture texture)
        {
            if (texture == null || material == null) return;
            try { material.mainTexture = texture; } catch { }
            try { material.SetTexture("_BaseMap", texture); } catch { }
            try { material.SetTexture("_MainTex", texture); } catch { }
        }

        private static Material GetLastMaterialView()
        {
            if (_lastMaterial == IntPtr.Zero)
                return null;
            if (_lastMaterialView == null ||
                _lastMaterialViewPtr != _lastMaterial)
            {
                _lastMaterialViewPtr = _lastMaterial;
                _lastMaterialView = new Material(_lastMaterial);
            }
            return _lastMaterialView;
        }

        private static string ResolveBackgroundPath(
            int generation,
            string chartKey)
        {
            if (_backgroundPathResolved &&
                _resolvedBackgroundGeneration == generation &&
                string.Equals(
                    _resolvedBackgroundKey,
                    chartKey,
                    StringComparison.Ordinal))
                return _resolvedBackgroundPath;

            string path = FindBackgroundFile(chartKey);
            _resolvedBackgroundGeneration = generation;
            _resolvedBackgroundKey = chartKey;
            _resolvedBackgroundPath = path;
            _backgroundPathResolved = true;
            return path;
        }

        /// <summary>
        /// trackdisplay 的黑色背景阴影。
        ///
        /// 不创建任何 Renderer / GameObject。把当前背景贴图和径向柔边 mask
        /// 合成到一张持久 RenderTexture 里，再把背景材质的贴图临时替换成它。
        /// 这样阴影天然位于所有物件下方、背景之上，并且与背景材质同生命周期。
        /// </summary>





        /// <summary>
        /// Returns only a background explicitly assigned by the active song's
        /// config. A folder-local background.png or a global fallback must not
        /// leak into charts that did not request a custom background.
        /// </summary>
        internal static string FindBackgroundFile(string chartKey)
        {
            try
            {
                InFalsusChartExt.CustomSong.Lifecycle.CustomSongRuntime
                    .TryGetChartByAnyKey(
                        chartKey,
                        out InFalsusChartExt.CustomSong.Discovery
                            .CustomChartPlan chart);
                string backgroundPath =
                    chart?.BackgroundPath ??
                    chart?.Song?.BackgroundFor(0);
                if (!string.IsNullOrWhiteSpace(backgroundPath) &&
                    File.Exists(backgroundPath))
                {
                    return backgroundPath;
                }
            }
            catch { }
            return null;
        }
    }

}
