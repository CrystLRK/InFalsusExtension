using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Events;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
#if MELONLOADER
using Il2Cppifapp.Game.Animation;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Common;
using RehearsalText = Il2CppFastText.FastText;
#elif BEPINEX
using ifapp.Game.Animation;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
using RehearsalText = FastText.FastText;
#endif

namespace InFalsusChartExt
{
    /// <summary>Runs the original InitialAnimation root in a request-owned scene.</summary>
    internal sealed class OwnedRehearsalBanner : IDisposable
    {
        private const string SceneKey = "StorySongTransitionScene";
        private const string SceneGuid = "68f68491d98d243489a916de6ed67fb5";
        private const double PrepareTimeout = 12.0;
        private const double PlaybackTimeout = 10.0;
        private static OwnedRehearsalBanner _active;

        private readonly int _variant;
        private readonly SongSelectScene _source;
        private readonly AsyncOperationHandle<SceneInstance> _load;
        private UnityAction<Scene, LoadSceneMode> _loaded;
        private AsyncOperationHandle<SceneInstance> _unload;
        private AsyncOperation _activation;
        private Scene _scene;
        private string _sceneName;
        private GameObject _root, _revealRoot;
        private WrappedPlayableDirector _director, _revealDirector;
        private int _preparedFrame = -1;
        private bool _playing, _revealing;
        private bool _captured, _disposed, _releasing;
        private double _deadline;

        private OwnedRehearsalBanner(SongSelectScene source, bool boss)
        {
            _source = source;
            _variant = boss ? 1 : 0;
            _deadline = Time.realtimeSinceStartupAsDouble + PrepareTimeout;
            _loaded = DelegateSupport.ConvertDelegate<UnityAction<Scene, LoadSceneMode>>(
                new Action<Scene, LoadSceneMode>(OnSceneLoaded));
            SceneManager.add_sceneLoaded(_loaded);
            try
            {
                _load = Addressables.LoadSceneAsync((Il2CppSystem.String)SceneKey,
                    LoadSceneMode.Additive, false, 100);
            }
            catch
            {
                Unsubscribe();
                throw;
            }
        }

        internal static OwnedRehearsalBanner TryBegin(SongSelectScene source, bool boss)
        {
            try
            {
                if (_active != null) return null;
                return _active = new OwnedRehearsalBanner(source, boss);
            }
            catch (Exception error)
            {
                Warn(error);
                return null;
            }
        }

        // No native story route registers this scene as an input or gameplay owner.
        internal static bool OwnsScene(string name) =>
            _active?._sceneName != null && !string.IsNullOrEmpty(name) &&
            (string.Equals(name, SceneGuid, StringComparison.Ordinal) ||
                string.Equals(name, _active._sceneName, StringComparison.Ordinal));

        internal static void RetireDisposed()
        {
            if (_active?._disposed == true) _active.Advance();
        }

        internal bool HasPresentedFirstFrame()
        {
            Advance();
            if (_disposed || (_preparedFrame >= 0 && _preparedFrame != Time.frameCount))
                return true;
            if (Time.realtimeSinceStartupAsDouble < _deadline) return false;
            Warn(new TimeoutException("original rehearsal banner did not prepare"));
            Dispose();
            return true;
        }

        internal bool Finished()
        {
            if (!HasPresentedFirstFrame()) return false;
            if (_disposed) return true;
            try
            {
                if (!_playing)
                {
                    _director.IfceRef0171();
                    _playing = true;
                    _deadline = Time.realtimeSinceStartupAsDouble + PlaybackTimeout;
                }
                if (!_revealing && _director.IfceRef0041)
                {
                    _root.SetActive(false);
                    _revealRoot.SetActive(true);
                    _revealDirector.IfceRef0171();
                    _revealing = true;
                    _deadline = Time.realtimeSinceStartupAsDouble + PlaybackTimeout;
                }
                if (_revealing && _revealDirector.IfceRef0041)
                {
                    Dispose();
                    return true;
                }
                if (Time.realtimeSinceStartupAsDouble < _deadline) return false;
                Warn(new TimeoutException(_revealing
                    ? "original rehearsal difficulty reveal did not finish"
                    : "original rehearsal banner did not finish"));
            }
            catch (Exception error) { Warn(error); }
            Dispose();
            return true;
        }

        private void Advance()
        {
            try
            {
                if (_releasing)
                {
                    if (_unload == null || !_unload.IsValid() || _unload.IsDone) Retire();
                    return;
                }
                if (_activation == null)
                {
                    if (!_load.IsDone) return;
                    if (_load.Status != AsyncOperationStatus.Succeeded)
                    {
                        _load.Release();
                        Dispose();
                        Retire();
                        return;
                    }
                    var instance = _load.Result;
                    if (instance == null || !instance.Scene.IsValid())
                        throw new InvalidOperationException("original transition scene handle is invalid");
                    _scene = instance.Scene;
                    _sceneName = _scene.name ?? SceneGuid;
                    // An Addressables load paused at activation must be consumed
                    // even when its original request cancelled.
                    _activation = instance.ActivateAsync();
                    return;
                }
                if (!_activation.isDone) return;
                if (!_captured)
                {
                    Warn(new InvalidOperationException("original transition scene did not expose its animation root"));
                    Dispose();
                }
                if (!_disposed) return;
                _unload = Addressables.UnloadSceneAsync(_load, true);
                _releasing = true;
            }
            catch (Exception error)
            {
                Warn(error);
                Dispose();
                if (!_scene.IsValid() && _load != null && _load.IsValid() && _load.IsDone)
                {
                    _load.Release();
                    Retire();
                }
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Additive || scene.handle != _scene.handle) return;
            try
            {
                var roots = new Il2CppSystem.Collections.Generic.List<GameObject>();
                scene.GetRootGameObjects(roots);
                StorySongTransitionScene transition = null;
                for (int i = 0; i < roots.Count; i++)
                {
                    var candidate = roots[i];
                    if (candidate == null) continue;
                    // sceneLoaded runs before Start. Only our loaded copy is
                    // changed, before any original story controls can start.
                    var controller = candidate.GetComponent<StorySongTransitionScene>();
                    if (controller != null) transition = controller;
                    candidate.SetActive(false);
                }
                _captured = true;
                if (_disposed) return;
                if (transition == null)
                    throw new InvalidOperationException("original transition controller is missing");
                _director = transition.initialTransitionAnimation;
                _revealDirector = transition.videoBgaTransitionAnimation;
                var container = transition.initialTransitionAnimationContainer;
                if (_director == null || container == null || _director.gameObject != container.gameObject ||
                    !IsOwnRoot(container.gameObject) || _revealDirector == null ||
                    !IsOwnRoot(_revealDirector.gameObject) || _revealDirector.gameObject == container.gameObject)
                    throw new InvalidOperationException("original rehearsal animation roots are invalid");
                _root = container.gameObject;
                _revealRoot = _revealDirector.gameObject;
                PrepareVariant(transition);
                PrepareReveal(transition);
                _root.SetActive(true);
#if LAYER_CANVAS
                _director.IfceRef0407(false);
#else
                _director.IfceRef0172(false);
#endif
                _preparedFrame = Time.frameCount;
            }
            catch (Exception error) { Warn(error); Dispose(); }
            finally { Unsubscribe(); }
        }

        private bool IsOwnRoot(GameObject root) =>
            root.scene.handle == _scene.handle && root.transform.parent == null;

        private static bool IsInRoot(Component node, GameObject root) =>
            node != null && node.gameObject.scene.handle == root.scene.handle &&
            node.transform.IsChildOf(root.transform);

        private bool BelongsToAnimation(Constrained2D node) =>
            IsInRoot(node, _root) || IsInRoot(node, _revealRoot);

        private static void DisableInReveal(Component node, GameObject root)
        {
            if (IsInRoot(node, root)) node.gameObject.SetActive(false);
        }

        private void PrepareReveal(StorySongTransitionScene transition)
        {
            // The native reveal animates visuals. The source SongSelectScene
            // owns the real difficulty and start controls after the reveal.
            foreach (var button in transition.difficultyButtons)
                DisableInReveal(button, _revealRoot);
            DisableInReveal(transition.mainActionButton, _revealRoot);
            DisableInReveal(transition.giveUpButton, _revealRoot);
            DisableInReveal(transition.settingsButton, _revealRoot);
            DisableInReveal(transition.videoPlayer, _revealRoot);
            foreach (var element in _variant == 0 ? transition.bossFrameElements : transition.normalFrameElements)
                DisableInReveal(element, _revealRoot);

            var card = _source != null ? _source.largeSongCard : null;
            if (card == null) throw new InvalidOperationException("rehearsal song card is unavailable");
            CopyText(card.songNames, transition.songTitle);
            CopyText(card.artistNames, transition.artistText);
            foreach (var element in transition.illustratorElements)
                DisableInReveal(element, _revealRoot);
            DisableInReveal(transition.illustratorText, _revealRoot);
            if (!IsInRoot(transition.jacket, _revealRoot))
                throw new InvalidOperationException("rehearsal jacket does not belong to the reveal");
            Material jacket = null;
            foreach (var image in card.jackets)
            {
                if (image == null || !image.gameObject.activeInHierarchy || image.IfceRef0038 == null) continue;
                jacket = image.IfceRef0038;
                break;
            }
            if (jacket != null) transition.jacket.IfceRef0039(jacket, false);
            else DisableInReveal(transition.jacket, _revealRoot);
        }

        private void CopyText(Il2CppReferenceArray<RehearsalText> values, Il2CppReferenceArray<Constrained2D> targets)
        {
            if (values == null || values.Length == 0 || values[0] == null) return;
            var parameters = values[0].textParameters;
            foreach (var target in targets)
            {
                if (!IsInRoot(target, _revealRoot) || target.IfceRef0048 == null) continue;
                var family = values[0].FontFamilyAsset;
                if (family != null) target.IfceRef0048.SetFontFamilyAsset(family);
                target.IfceRef0048.SetText(ref parameters);
            }
        }

        private void PrepareVariant(StorySongTransitionScene transition)
        {
            // Same material, color and blend assignments as Start. The initial
            // director's existing track bindings and timing remain intact.
            var textures = transition.textureMappings;
            for (int i = 0; i < textures.Length; i++)
            {
                var mapping = textures[i];
                var material = mapping.Materials[_variant];
                for (int j = 0; j < mapping.Targets.Length; j++)
                {
                    var target = mapping.Targets[j];
                    if (BelongsToAnimation(target)) target.IfceRef0039(material, false);
                }
            }

            var colors = transition.colorMappings;
            for (int i = 0; i < colors.Length; i++)
            {
                var mapping = colors[i];
                var details = mapping.Colors[_variant];
                for (int j = 0; j < mapping.Targets.Length; j++)
                {
                    var target = mapping.Targets[j];
                    if (!BelongsToAnimation(target)) continue;
                    var main = details.MainColor;
                    target.IfceRef0110(ref main);
                    switch ((int)details.TargetBlendEffect)
                    {
                        case 0: target.IfceRef0111(); break;
                        case 1: target.IfceRef0112(details.BlendEffectColor); break;
                        case 2: target.IfceRef0113(details.BlendEffectColor); break;
                        case 3: target.IfceRef0114(details.BlendEffectColor); break;
                    }
                }
            }

            foreach (var mapping in transition.colorTextMappings)
            {
                var color = mapping.Colors[_variant];
                foreach (var target in mapping.Targets)
                    if (BelongsToAnimation(target) && target.IfceRef0048 != null)
                        target.IfceRef0048.SetTextColor(color.Top, color.Bottom);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_root != null) _root.SetActive(false);
            if (_revealRoot != null) _revealRoot.SetActive(false);
            _director = null;
            _revealDirector = null;
            _root = null;
            _revealRoot = null;
        }

        private void Retire()
        {
            Unsubscribe();
            if (ReferenceEquals(_active, this)) _active = null;
        }

        private void Unsubscribe()
        {
            if (_loaded == null) return;
            SceneManager.remove_sceneLoaded(_loaded);
            _loaded = null;
        }

        private static void Warn(Exception error) =>
            ChartExtMod.Log.Warning("[CustomSong] original rehearsal banner: " + error.Message);
    }
}
