using System;
using Il2CppInterop.Runtime;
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
#elif BEPINEX
using ifapp.Game.Animation;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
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
        private readonly AsyncOperationHandle<SceneInstance> _load;
        private UnityAction<Scene, LoadSceneMode> _loaded;
        private AsyncOperationHandle<SceneInstance> _unload;
        private AsyncOperation _activation;
        private Scene _scene;
        private string _sceneName;
        private GameObject _root;
        private WrappedPlayableDirector _director;
        private bool _captured, _disposed, _releasing;
        private double _deadline;

        private OwnedRehearsalBanner(bool boss)
        {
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

        internal static OwnedRehearsalBanner TryBegin(bool boss)
        {
            try
            {
                if (_active != null) return null;
                return _active = new OwnedRehearsalBanner(boss);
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

        internal bool Finished()
        {
            Advance();
            if (_disposed) return true;
            try
            {
                if (_director != null && _director._A)
                {
                    Dispose();
                    return true;
                }
                if (Time.realtimeSinceStartupAsDouble < _deadline) return false;
                Warn(new TimeoutException("original rehearsal banner did not finish"));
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
                var container = transition.initialTransitionAnimationContainer;
                if (_director == null || container == null || _director.gameObject != container.gameObject ||
                    container.gameObject.scene.handle != scene.handle || container.transform.parent != null)
                    throw new InvalidOperationException("original initial animation is not a scene root");
                _root = container.gameObject;
                _root.SetActive(true);
                PrepareVariant(transition);
                _director._JfA(false);
                _deadline = Time.realtimeSinceStartupAsDouble + PlaybackTimeout;
            }
            catch (Exception error) { Warn(error); Dispose(); }
            finally { Unsubscribe(); }
        }

        private bool BelongsToBanner(Constrained2D node) =>
            node != null && node.gameObject.scene.handle == _scene.handle && node.transform.IsChildOf(_root.transform);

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
                    if (BelongsToBanner(target)) target._irA(material, false);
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
                    if (!BelongsToBanner(target)) continue;
                    var main = details.MainColor;
                    target._FrA(ref main);
                    switch ((int)details.TargetBlendEffect)
                    {
                        case 0: target._orA(); break;
                        case 1: target._MrA(details.BlendEffectColor); break;
                        case 2: target._nrA(details.BlendEffectColor); break;
                        case 3: target._NrA(details.BlendEffectColor); break;
                    }
                }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_root != null) _root.SetActive(false);
            _director = null;
            _root = null;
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
