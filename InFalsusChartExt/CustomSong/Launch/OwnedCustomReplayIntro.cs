using System;
using System.Collections;
using System.IO;
using System.Threading;
using InFalsusChartExt.CustomSong.Audio;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
#if MELONLOADER
using Il2Cpp_g;
using Il2CppLowiro.UI.Projection;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Common;
#elif BEPINEX
using _g;
using Lowiro.UI.Projection;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
#endif

namespace InFalsusChartExt
{
    // The native scene still owns song UI, input registration and the reveal.
    // This driver inserts one local video into its scene-owned red entry.
    internal sealed class OwnedCustomReplayIntro : IDisposable
    {
        private const double Timeout = 8;
        private const double SkipEdgeSeconds = 2.5;
        private const int NativeRevealWait = 6;
        private const string SceneName = "StorySongTransitionScene";
        private const string SceneGuid = "68f68491d98d243489a916de6ed67fb5";
        private const string RedReveal = "boss_song_reveal_bga.mp4";
        private const string NormalReveal = "normal_song_reveal_bga.mp4";
        private IDisposable _lease;
        private GameObject _root;
        private VideoPlayer _player;
        private OwnedRehearsalAudio _audio;
        private VideoPlayer.EventHandler _end;
        private VideoPlayer.ErrorEventHandler _error;
        private StorySongTransitionScene _target;
        private Constrained2D _surface;
        private Material _originalMaterial;
        private Material _movieMaterial;
        private float _originalOpacity;
        private Vector2 _originalSurfaceSize;
        private bool _surfaceResized;
        private int _finished;
        private bool _disposed;
        private bool _mediaReleased;
        private bool _claimed;
        private bool _frameBound;
        private readonly double _prepareDeadline;
        internal bool NeedsReturn { get; private set; }
        internal bool Ready => !_mediaReleased && _player != null && Volatile.Read(ref _finished) == 0 &&
            _player.isPrepared && _player.width > 0 && _player.height > 0;

        private OwnedCustomReplayIntro()
        {
            _prepareDeadline = Time.realtimeSinceStartupAsDouble + Timeout;
        }

        internal static OwnedCustomReplayIntro TryPrepare(ValidatedCustomChartBlueprint blueprint,
            CustomLibraryGeneration generation)
        {
            if (generation == null || blueprint?.AnomalyMedia == null || generation.Retired ||
                generation.Number != blueprint.LibraryGeneration) return null;
            var intro = new OwnedCustomReplayIntro();
            try
            {
                if (!blueprint.AnomalyMedia.TryGetSnapshotVideo(generation.Inputs?.Root, out var path, out var problem) ||
                    !File.Exists(path))
                {
                    if (problem != null) Log(problem);
                    return null;
                }
                intro._lease = generation.Acquire();
                intro._root = new GameObject("IFCE Owned Rehearsal Intro");
                UnityEngine.Object.DontDestroyOnLoad(intro._root);
                var player = intro._root.AddComponent<VideoPlayer>();
                intro._player = player;
                player.playOnAwake = false;
                player.source = VideoSource.Url;
                player.isLooping = false;
                player.renderMode = VideoRenderMode.APIOnly;
                player.audioOutputMode = VideoAudioOutputMode.None;
                player.url = new Uri(path).AbsoluteUri;
                intro._end = DelegateSupport.ConvertDelegate<VideoPlayer.EventHandler>(
                    new Action<VideoPlayer>(p => intro.EndPlayback(p, null)));
                intro._error = DelegateSupport.ConvertDelegate<VideoPlayer.ErrorEventHandler>(
                    new Action<VideoPlayer, string>(intro.EndPlayback));
                player.add_loopPointReached(intro._end);
                player.add_errorReceived(intro._error);
                player.Prepare();
                try { intro._audio = OwnedRehearsalAudio.Prepare(path, generation.Acquire); }
                catch (Exception error) { Log(error.Message); }
                return intro;
            }
            catch (Exception error)
            {
                Log(error.Message);
                intro.Dispose();
                return null;
            }
        }

        internal bool Preparing()
        {
            if (Volatile.Read(ref _finished) != 0) return false;
            if (Ready && _audio?.Preparing != true) return false;
            if (Time.realtimeSinceStartupAsDouble < _prepareDeadline) return true;
            if (!Ready) Log("本地片头准备超时，进入原版普通过渡");
            return false;
        }

        private void EndPlayback(VideoPlayer player, string problem)
        {
            if (_player == null || player == null || player.Pointer != _player.Pointer) return;
            if (Interlocked.Exchange(ref _finished, 1) == 0 && problem != null) Log(problem);
        }

        internal static bool MatchesNativeLoad(Scene scene)
        {
            if (!scene.IsValid() || (scene.name != SceneName && scene.name != SceneGuid)) return false;
            var manager = _YE._gPA;
            var request = manager?._HPA;
            if (request == null || (request._mPA != SceneName && request._mPA != SceneGuid)) return false;
            var handle = manager._iPA;
            if (handle == null || !handle.IsValid()) return false;
            var outer = handle.InternalOp;
            SceneProvider.SceneOp native = null;
            var operation = outer;
            for (int depth = 0; depth < 3 && operation != null; depth++)
            {
                native = operation.TryCast<SceneProvider.SceneOp>();
                if (native != null) break;
                var wrapped = operation.TryCast<ChainOperationTypelessDepedency<SceneInstance>>()?.m_WrappedOp;
                operation = wrapped != null && wrapped.IsValid() ? wrapped.InternalOp : null;
            }
            var loaded = native?.m_Inst;
            var current = manager._iPA;
            return loaded != null && loaded.Scene.IsValid() && loaded.Scene.handle == scene.handle &&
                current != null && current.IsValid() && current.Version == handle.Version &&
                manager._HPA?.Pointer == request.Pointer && current.InternalOp?.Pointer == outer?.Pointer;
        }

        internal static StorySongTransitionScene FindSceneController(Scene scene)
        {
            var roots = new Il2CppSystem.Collections.Generic.List<GameObject>();
            scene.GetRootGameObjects(roots);
            StorySongTransitionScene target = null;
            for (int i = 0; i < roots.Count; i++)
            {
                var candidate = roots[i]?.GetComponent<StorySongTransitionScene>();
                if (candidate == null) continue;
                if (target != null) return null;
                target = candidate;
            }
            return target != null && target.gameObject.scene.handle == scene.handle ? target : null;
        }

        internal void Attach(Scene scene, StorySongTransitionScene target)
        {
            if (!Ready) return;
            if (target == null || !target.enabled || target.didStart ||
                target.bossIntroBgaPlayer == null || target.gameObject.scene.handle != scene.handle) return;

            var red = FindReveal(target.dataAccess?.VideoFiles, RedReveal);
            var normal = FindReveal(target.dataAccess?.VideoFiles, NormalReveal);
            var surface = target.bossIntroBgaPlayer.targetOutput;
            if (red == null || normal == null || surface == null || surface.gameObject.scene.handle != scene.handle)
            {
                Log("原版片头输出或揭示素材未就绪，交回原版普通过渡");
                return;
            }

            _target = target;
            _surface = surface;
            _originalMaterial = surface._H;
            _originalOpacity = surface._E.a;
            _originalSurfaceSize = surface.constrained2DTransform.sizeInPixels;
            if (_originalMaterial == null)
            {
                Log("原版视频输出材质未就绪，交回原版普通过渡");
                return;
            }
            SceneManager.MoveGameObjectToScene(_root, scene);
            target.enabled = false;
            _claimed = true;
            try
            {
                // Run the unchanged shared initializer once, before automatic
                // Start. Its first iterator yield occurs before banner playback.
                // All later work belongs to this particular controller.
                target.Start();
                target.StopAllCoroutines();
                var setupAudio = target._ST;
                if (setupAudio != null && setupAudio._fiA()) setupAudio.Dispose();
                target._ST = null;
                try
                {
                    ApplyVariant(target, 1);
                    var reveal = target._SP(StorySongTransitionScene._Zc._WT, red, 0.5f);
                    var state = reveal?.TryCast<StorySongTransitionScene._AC>()
                        ?? throw new InvalidOperationException("原版红色入场迭代器不匹配");
                    Log($"接管本次重演控制器 scene={scene.handle} instance={target.GetInstanceID()}");
                    StartRoutine(target, Run(reveal, state));
                }
                catch (Exception error)
                {
                    Log(error.Message);
                    ReleaseMedia();
                    ApplyVariant(target, 0);
                    target.StartCoroutine(target._SP(StorySongTransitionScene._Zc._wT, normal, 0.5f));
                }
            }
            catch (Exception error)
            {
                Log(error.Message);
                ReleaseMedia();
                NeedsReturn = true;
            }
        }

        private static AssetReferenceT<VideoClip> FindReveal(VideoFiles files, string name)
        {
            var entries = files?.entries;
            if (entries == null) return null;
            foreach (var entry in entries)
                if (string.Equals(entry.AssetName, name, StringComparison.OrdinalIgnoreCase))
                    return entry.Asset;
            return null;
        }

        private static void StartRoutine(StorySongTransitionScene target, IEnumerator routine)
        {
#if BEPINEX
            target.StartCoroutine(routine.WrapToIl2Cpp());
#elif MELONLOADER
            MelonLoader.MelonCoroutines.Start(routine);
#endif
        }

        private IEnumerator Run(Il2CppSystem.Collections.IEnumerator native, StorySongTransitionScene._AC state)
        {
            try
            {
                while (!_disposed && NativeNext(native))
                {
                    if (!_mediaReleased && state._Fu == NativeRevealWait)
                    {
                        // The native iterator has reset the entry timeline and
                        // prepared its reveal clip. It has not played it yet.
                        yield return null;
                        if (!_disposed && BeginMovie())
                            while (!_disposed && MovieRunning()) yield return null;
                        ReleaseMedia();
                    }
                    if (!_disposed) yield return native.Current;
                }
            }
            finally
            {
                try { native?.TryCast<Il2CppSystem.IDisposable>()?.Dispose(); }
                catch (Exception error) { Log(error.Message); }
                ReleaseMedia();
            }
        }

        private bool NativeNext(Il2CppSystem.Collections.IEnumerator native)
        {
            try
            {
                if (_target == null || !_target.gameObject.scene.isLoaded) return false;
                if (native.MoveNext()) return true;
                if (!_target._VT)
                {
                    Log("原版重演入场结束时难度页未就绪");
                    NeedsReturn = true;
                }
                return false;
            }
            catch (Exception error)
            {
                Log(error.Message);
                NeedsReturn = true;
                return false;
            }
        }

        private double _movieDeadline;
        private long _lastFrame = -1;

        private bool BeginMovie()
        {
            try
            {
                if (!Ready || _surface == null) return false;
                _movieMaterial = new Material(_originalMaterial) { name = "IFCE Owned Rehearsal Video Output" };
                try
                {
                    string issue = _audio?.OpenPaused();
                    if (issue != null) Log(issue);
                }
                catch (Exception error) { Log(error.Message); ReleaseAudio(); }
                _player.Play();
                _movieDeadline = Time.realtimeSinceStartupAsDouble + Timeout;
                return true;
            }
            catch (Exception error) { Log(error.Message); return false; }
        }

        private bool MovieRunning()
        {
            try
            {
                if (_target == null || !_target.gameObject.scene.isLoaded || _player == null ||
                    Volatile.Read(ref _finished) != 0 || _target._UT) return false;
                if (_player.frame > _lastFrame)
                {
                    _lastFrame = _player.frame;
                    _movieDeadline = Time.realtimeSinceStartupAsDouble + Timeout;
                }
                if (!_frameBound &&
                    _player.texture is Texture frame && frame != null && _player.frame >= 0)
                {
                    var projection = ProjectionValues.CameraPixelSize;
                    if (!float.IsFinite(projection.x) || !float.IsFinite(projection.y) ||
                        projection.x <= 0 || projection.y <= 0)
                        return Time.realtimeSinceStartupAsDouble < _movieDeadline;
                    _surface._YQA(new Vector2(projection.x, projection.y));
                    _surfaceResized = true;
                    _movieMaterial.mainTexture = frame;
                    _surface._irA(_movieMaterial, false);
                    _surface._jrA(1);
                    _frameBound = true;
                    try { _audio?.Start(_player.time); }
                    catch (Exception error) { Log(error.Message); ReleaseAudio(); }
                    Log("本地片头首帧已交给原版视频输出");
                }
                double time = _player.time;
                double length = _player.length;
                _target._uT = _frameBound && double.IsFinite(time) && time >= 0 &&
                    double.IsFinite(length) && length > 0 && time < length &&
                    (length <= 2 * SkipEdgeSeconds ||
                     time > SkipEdgeSeconds && time < length - SkipEdgeSeconds);
                if (Time.realtimeSinceStartupAsDouble < _movieDeadline) return true;
                Log("本地片头停止推进，继续原难度页");
                return false;
            }
            catch (Exception error) { Log(error.Message); return false; }
        }

        private static void ApplyVariant(StorySongTransitionScene target, int index)
        {
            var bounds = target.gameObject.scene.handle;
            foreach (var mapping in target.textureMappings)
                foreach (var node in mapping.Targets)
                    if (IsInScene(node, bounds)) node._irA(mapping.Materials[index], false);
            foreach (var mapping in target.colorMappings)
            {
                var style = mapping.Colors[index];
                foreach (var node in mapping.Targets)
                {
                    if (!IsInScene(node, bounds)) continue;
                    var main = style.MainColor;
                    node._FrA(ref main);
                    switch ((int)style.TargetBlendEffect)
                    {
                        case 0: node._orA(); break;
                        case 1: node._MrA(style.BlendEffectColor); break;
                        case 2: node._nrA(style.BlendEffectColor); break;
                        case 3: node._NrA(style.BlendEffectColor); break;
                    }
                }
            }
            foreach (var mapping in target.colorTextMappings)
            {
                var color = mapping.Colors[index];
                foreach (var node in mapping.Targets)
                    if (IsInScene(node, bounds)) node._krA(color.Top, color.Bottom);
            }
            foreach (var node in target.normalFrameElements)
                if (IsInScene(node, bounds)) node.gameObject.SetActive(index == 0);
            foreach (var node in target.bossFrameElements)
                if (IsInScene(node, bounds)) node.gameObject.SetActive(index != 0);
            if (IsInScene(target.giveUpButtonBacking, bounds))
                target.giveUpButtonBacking._irA(index == 0 ? target.giveUpButtonBackingNormalMaterial :
                    target.giveUpButtonBackingBossMaterial, false);
            if (IsInScene(target.giveUpButtonHover, bounds))
                target.giveUpButtonHover._irA(index == 0 ? target.giveUpButtonHoverNormalMaterial :
                    target.giveUpButtonHoverBossMaterial, false);
        }

        private static bool IsInScene(Constrained2D node, int handle) =>
            node != null && node.gameObject.scene.handle == handle;

        internal void ConfirmLoaded(StorySongTransitionScene target)
        {
            if (!_claimed)
            {
                Log("载入未取得独占的重演控制器，使用原版普通过渡");
                ReleaseMedia();
            }
            else if (target != _target) NeedsReturn = true;
        }

        private void ReleaseMedia()
        {
            if (_mediaReleased) return;
            _mediaReleased = true;
            ReleaseAudio();
            try
            {
                if (_claimed && _target != null)
                {
                    _target._uT = false;
                    _target._UT = false;
                }
                if (_surfaceResized && _surface != null)
                {
                    _surface._YQA(_originalSurfaceSize);
                    _surface._irA(_originalMaterial, false);
                    _surface._jrA(_originalOpacity);
                }
            }
            catch (Exception error) { Log(error.Message); }
            try
            {
                if (_player != null)
                {
                    if (_end != null) _player.remove_loopPointReached(_end);
                    if (_error != null) _player.remove_errorReceived(_error);
                    _player.Stop();
                }
            }
            catch (Exception error) { Log(error.Message); }
            if (_root != null) UnityEngine.Object.Destroy(_root);
            if (_movieMaterial != null) UnityEngine.Object.Destroy(_movieMaterial);
            _lease?.Dispose();
            _lease = null;
            _root = null;
            _player = null;
            _movieMaterial = null;
        }

        private void ReleaseAudio()
        {
            var audio = _audio;
            _audio = null;
            try { audio?.Dispose(); }
            catch (Exception error) { Log(error.Message); }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            ReleaseMedia();
        }

        private static void Log(string message)
        {
            try { ChartExtMod.Log.Warning("[CustomSong] rehearsal video: " + message); }
            catch { }
        }
    }
}
