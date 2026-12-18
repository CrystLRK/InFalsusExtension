using System;
using System.Collections;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using InFalsusChartExt.CustomSong.Install;
#if MELONLOADER
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
#if LAYER_CANVAS
using UiSettingsLayer = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasSettingsLayer;
#else
using Il2Cppifapp.Game.UI.Settings;
#endif
using IfceRef0090;
using IfceRef0063;
using SceneNotice = IfceRef0187.IfceRef0188;
#if LAYER_CANVAS
using Triangle = Il2Cpp.GenericLayerCanvasTriangleTransition;
#else
using Triangle = Il2Cpp.GenericTriangleTransition;
#endif
#elif BEPINEX
using ifapp.Game.Input;
using ifapp.Game.Scenes;
#if LAYER_CANVAS
using UiSettingsLayer = ifapp.Game.UI.LayerCanvas.LayerCanvasSettingsLayer;
#else
using ifapp.Game.UI.Settings;
#endif
using IfceRef0091;
#if LAYER_CANVAS
using IfceRef0401;
#else
using IfceRef0035;
#endif
using SceneNotice = IfceRef0189.IfceRef0188;
#if LAYER_CANVAS
using Triangle = global::GenericLayerCanvasTriangleTransition;
#else
using Triangle = global::GenericTriangleTransition;
#endif
#endif
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace InFalsusChartExt
{
    /// <summary>Dedicated complete unload-first flags=3 menu flow; no shared Core coroutine is changed.</summary>
    internal sealed class OwnedCustomLibraryMenuFlow : IDisposable
    {
        private readonly Component _source;
        private readonly SceneKey _sourceHandle;
        private readonly int _sourceInstance;
        private readonly string _sourceName, _sourceKey;
        private readonly CoreScene _core;
        private readonly UiSettingsLayer _settings;
        private readonly Il2Cppifapp.Game.Data.DataAccess _data;
        private readonly Func<IEnumerator> _afterUnload;
        private readonly Action _commit;
        private readonly Func<bool> _cleanupReady;
        private readonly Func<bool> _admission;
        private readonly List<object> _callbacks = new();
        private UnityAction<Scene> _unloaded;
        private IEnumerator _routine;
        private bool _sourceUnloaded, _locked, _disposed;
        private SceneKey _watchedHandle;
        private bool _watchedUnloaded;
        private Exception _operationError;
        private double _operationDeadline;
        private int _uploadSlice;
        private bool _uploadChanged;
        private HubScene _target;
        private SceneInstance _targetScene;
        private bool _loaded;
        private OwnedCustomLibrarySceneUnload _unloadOperation;
        private OwnedCustomLibrarySceneLoad _loadOperation;
        private bool _hasTargetScene;
        private long _operationGeneration;
        internal string Stage { get; private set; } = "ClosingSettings";
        internal bool Completed { get; private set; }
        internal Exception Error { get; private set; }
        internal bool HasLeftSource => _sourceUnloaded;
        internal bool Recovering { get; private set; }
        internal bool TargetUnloaded => _target == null || _watchedUnloaded;

        internal OwnedCustomLibraryMenuFlow(Component source, UiSettingsLayer settings,
            Func<IEnumerator> afterUnload, Func<bool> cleanupReady, Action commit, Func<bool> admission)
        {
#if LAYER_CANVAS
            if (source is not SongSelectScene && source is not HubScene && source is not TitleSceneV2)
#else
            if (source is not SongSelectScene && source is not HubScene && source is not TitleScene)
#endif
                throw new InvalidOperationException("Unsupported custom reload settings source");
            _source = source; _settings = settings;
            _data = CustomLibraryReloadCoordinator.SourceData(source);
            if (_data?.SongData == null || _data.PackData == null || _data.DynamicStringMapping == null)
                throw new InvalidOperationException("Custom menu data owners are unavailable");
            var scene = source.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Custom reload source is not loaded");
            _sourceHandle = scene.IdentityKey(); _sourceName = scene.name; _sourceInstance = source.GetInstanceID();
#if LAYER_CANVAS
            _sourceKey = source is SongSelectScene ? "SongSelectScene" : source is HubScene ? "HubScene" : "TitleSceneV2";
            _core = CoreScene.IfceRef0403 ?? throw new InvalidOperationException("Core scene is unavailable");
#else
            _sourceKey = source is SongSelectScene ? "SongSelectScene" : source is HubScene ? "HubScene" : "TitleScene";
            _core = CoreScene.IfceRef0084 ?? throw new InvalidOperationException("Core scene is unavailable");
#endif
            _afterUnload = afterUnload; _cleanupReady = cleanupReady; _commit = commit; _admission = admission;
            _unloaded = DelegateSupport.ConvertDelegate<UnityAction<Scene>>(new Action<Scene>(OnUnloaded));
            SceneManager.add_sceneUnloaded(_unloaded);
            _operationDeadline = Time.realtimeSinceStartupAsDouble + 60;
            _routine = Run();
        }

        internal void Tick()
        {
            if (_disposed || Completed || Error != null) return;
            try { CheckOperation(); if (!_routine.MoveNext()) Completed = true; }
            catch (Exception error) { Error = error; (_routine as IDisposable)?.Dispose(); }
        }

#if LAYER_CANVAS
        private bool OwnsSourceInput()
        {
            var owner = InputManager.Instance?.GetCurrentInputReceiverHead(true);
            return owner != null && !owner.DisableInputEvents &&
                (owner.Pointer == _source.Pointer || owner.transform.IsChildOf(_source.transform));
        }
#endif
#if LAYER_CANVAS
        private Triangle Transition => _core.GenericLayerCanvasTriangleTransition;
#else
        private Triangle Transition => _core.genericTriangleTransition;
#endif
        private IEnumerator Run()
        {
            CheckSource();
            if (_settings == null || !_settings.gameObject.activeInHierarchy)
                throw new InvalidOperationException("Custom reload settings owner is no longer active");
#if LAYER_CANVAS
            _settings.IfceRef0415();
            while (_settings.self.isActiveAndEnabled || RuntimeCanvasUi.PrimaryClickInFlight() ||
                !Application.isFocused || !OwnsSourceInput())
            { CheckSource(); CheckAdmission(); CheckOperation(); yield return null; }
#else
            // Complete _hG close wrapper: start its native close tween, invoke
            // and consume the exact saved close callback; then wait for OnDisable.
            _settings.IfceRef0190();
            _settings.IfceRef0191?.Invoke();
            _settings.IfceRef0191 = null;
            while (_settings.gameObject.activeInHierarchy || InputContains(_settings) || InputContains(_settings.gameplayPanel))
            { CheckSource(); CheckAdmission(); yield return null; }
#endif
            CheckAdmission();
            Lock();
#if LAYER_CANVAS
            _core.LayerCanvasTextToolTip.IfceRef0416();
#else
            _core.UiTextToolTip.IfceRef0192();
#endif
            var audio = IfceRef0092.IfceRef0093.IfceRef0001;
            if (audio != null) IfceRef0002.IfceRef0076.IfceRef0077.IfceRef0193(audio, 0, 0.5);
            Transition.TimeMultiplier = 0.85f;
            while ((int)Transition.IfceRef0042() != 0) { CheckAdmission(); yield return null; }
#if LAYER_CANVAS
            Transition.IfceRef0410((Triangle.IfceRef0009)0);
#else
            Transition.IfceRef0060((Triangle.IfceRef0184)0);
#endif
            IfceRef0002.IfceRef0076.IfceRef0077.IfceRef0080((IfceRef0002.IfceRef0081)50, (IfceRef0002.IfceRef0033.IfceRef0082)8, 1);
            while ((int)Transition.IfceRef0042() != 2) { CheckAdmission(); yield return null; }
            CheckAdmission();
            audio = IfceRef0092.IfceRef0093.IfceRef0001;
            if (audio != null) { IfceRef0002.IfceRef0076.IfceRef0077.IfceRef0194(ref audio); IfceRef0092.IfceRef0093.IfceRef0001 = null; }
#if LAYER_CANVAS
            _core.LayerCanvasModal.IfceRef0156();
#else
            _core.UiModal.IfceRef0156();
#endif
            var saved = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<IfceRef0012.IfceRef0195>>(
                new Action<IfceRef0012.IfceRef0195>(_ => { }));
            _callbacks.Add(saved); IfceRef0012.IfceRef0043.IfceRef0044.IfceRef0196(saved);
            _uploadSlice = QualitySettings.asyncUploadTimeSlice;
            QualitySettings.asyncUploadTimeSlice = 33; _uploadChanged = true;
            IEnumerator unload = Unload(_sourceKey, _sourceHandle);
            using IDisposable unloadCleanup = unload as IDisposable;
            while (unload.MoveNext()) yield return null;
            while (!_sourceUnloaded || !_cleanupReady()) { CheckOperation(); yield return null; }
            Stage = "PublishLibrary";
            IEnumerator publication = _afterUnload();
            using IDisposable publicationCleanup = publication as IDisposable;
            while (publication.MoveNext()) yield return null;
            IfceRef0197.IfceRef0198();
            IEnumerator load = Load();
            using IDisposable loadCleanup = load as IDisposable;
            while (load.MoveNext()) yield return null;
            IEnumerator reveal = Reveal();
            using IDisposable revealCleanup = reveal as IDisposable;
            while (reveal.MoveNext()) yield return null;
            Stage = "CommitLibrary";
            _commit();
            Stage = "Completed";
        }

        private IEnumerator Load()
        {
            Stage = "LoadPreparation";
            _loaded = false; _target = null; _operationError = null;
            _hasTargetScene = false;
            long operation = checked(++_operationGeneration);
            _operationDeadline = Time.realtimeSinceStartupAsDouble + 60;
            _loadOperation = new OwnedCustomLibrarySceneLoad("HubScene");
            Stage = "LoadPending";
            while (!_loadOperation.Advance())
            {
                if (_loadOperation.Result != null)
                {
                    _targetScene = _loadOperation.Result;
                    _hasTargetScene = true;
                }
                CheckOperation(); yield return null;
            }
            OnLoaded(_loadOperation.Result, operation);
            CheckOperation();
            if (!_loaded) throw new InvalidOperationException("Completed custom menu load has no scene owner");
            Stage = "TargetReadiness";
            // Hub._DVA is constant true and _eVA is a no-op in the matched native build.
            // Awake takes actual Hub input ownership; wait for that and its real controls.
            while (!HubPrepared()) { CheckTarget(); CheckOperation(); yield return null; }
        }

        private IEnumerator Reveal()
        {
            Stage = "RevealTarget";
            // Retain the native transition's streaming/renderer cleanup phase.
            // No additional periodic GC or memory workaround is introduced.
            IfceRef0004.IfceRef0014.IfceRef0015.IfceRef0199();
            UnityEngine.Scripting.GarbageCollector.GCMode = UnityEngine.Scripting.GarbageCollector.Mode.Enabled;
            Il2CppSystem.GC.Collect(); Il2CppSystem.GC.WaitForPendingFinalizers();
            RestoreUploadSlice();
            _core.runtimeRendererFeaturesAccess.ClearAllEffects();
            IfceRef0002.IfceRef0200 sound = IfceRef0002.IfceRef0076.IfceRef0077.IfceRef0201((IfceRef0002.IfceRef0081)51, (IfceRef0002.IfceRef0033.IfceRef0082)8);
            try
            {
                double start = Time.realtimeSinceStartupAsDouble;
                while (Time.realtimeSinceStartupAsDouble - start < 0.1000000014901161 || sound.keepWaiting) yield return null;
#if LAYER_CANVAS
                Transition.IfceRef0417((Triangle.IfceRef0009)0);
#else
                Transition.IfceRef0091((Triangle.IfceRef0184)0);
#endif
                IfceRef0002.IfceRef0076.IfceRef0077.IfceRef0202(sound.IfceRef0001, IfceRef0004.IfceRef0203.IfceRef0041, (IfceRef0002.IfceRef0204)0);
                while (Transition.progress <= 1.5f) yield return null;
                Transition.IfceRef0205();
            }
            finally { sound?.Dispose(); }
            CheckTarget();
            _target.IfceRef0129();
            while (!HubPrepared() || !HubOwnsInput(true)) { CheckTarget(); CheckOperation(); yield return null; }
            IfceRef0012.IfceRef0206.IfceRef0207(IfceRef0012.IfceRef0043.IfceRef0044.IfceRef0208, IfceRef0012.IfceRef0043.IfceRef0044);
            SceneNotice.IfceRef0209("HubScene");
            Unlock();
#if LAYER_CANVAS
            if (!HubOwnsInput(false) || _target.DisableInputEvents || CoreScene.IfceRef0404)
#else
            if (!HubOwnsInput(false) || _target.DisableInputEvents || CoreScene.IfceRef0184)
#endif
                throw new InvalidOperationException("Custom reload Hub did not regain input ownership");
        }

        internal void BeginRecovery(Action restore)
        {
            if (_disposed || Recovering) throw new InvalidOperationException("Custom reload recovery already attempted");
            Recovering = true; Error = null; Completed = false; _operationError = null;
            (_routine as IDisposable)?.Dispose();
            _operationDeadline = Time.realtimeSinceStartupAsDouble + 60;
            _routine = Recover(restore);
        }

        private IEnumerator Recover(Action restore)
        {
            Lock();
            Stage = "RecoveryAdmission";
            if (_loadOperation?.Result != null)
            { _targetScene = _loadOperation.Result; _hasTargetScene = true; }
            if (_loadOperation?.IsUnresolved == true || _unloadOperation?.IsUnresolved == true)
                throw new InvalidOperationException("Scene operation is unresolved; restart required for safe recovery");
            if (_hasTargetScene && _targetScene.Scene.isLoaded)
            {
                IEnumerator unload = Unload("HubScene", _targetScene.Scene.IdentityKey());
                using IDisposable unloadCleanup = unload as IDisposable;
                while (unload.MoveNext()) yield return null;
                while (!_cleanupReady()) { CheckOperation(); yield return null; }
            }
            if (!_sourceUnloaded)
            {
                CheckSource(); restore(); RestoreUploadSlice();
                Transition.IfceRef0205(); Unlock(); yield break;
            }
            restore();
            IfceRef0197.IfceRef0198();
            IEnumerator load = Load();
            using IDisposable loadCleanup = load as IDisposable;
            while (load.MoveNext()) yield return null;
            IEnumerator reveal = Reveal();
            using IDisposable revealCleanup = reveal as IDisposable;
            while (reveal.MoveNext()) yield return null;
        }

        private IEnumerator Unload(string key, SceneKey handle)
        {
            Stage = "UnloadPreparation";
            // Construct and validate first. A recorded scene handle is not evidence
            // that an actual native unload has been dispatched.
            var operation = new OwnedCustomLibrarySceneUnload(key, handle);
            _unloadOperation = operation;
            _watchedHandle = handle; _watchedUnloaded = false;
            checked { ++_operationGeneration; }
            _operationError = null; _operationDeadline = Time.realtimeSinceStartupAsDouble + 60;
            Stage = "UnloadPending";
            while (!operation.Advance()) { CheckOperation(); yield return null; }
            Stage = "UnloadEvent";
            while (!_watchedUnloaded) { CheckOperation(); yield return null; }
        }

        private void OnLoaded(SceneInstance instance, long operation)
        {
            if (_disposed || Error != null || operation != _operationGeneration) return;
            try
            {
                Scene scene = instance.Scene;
                if (!scene.IsValid() || !scene.isLoaded || scene.IdentityKey() == _sourceHandle && !_sourceUnloaded)
                    throw new InvalidOperationException("Loaded custom menu scene identity is invalid");
                _targetScene = instance;
                _hasTargetScene = true;
                var roots = new Il2CppSystem.Collections.Generic.List<GameObject>();
                scene.GetRootGameObjects(roots);
                HubScene found = null;
                for (int i = 0; i < roots.Count; i++)
                {
                    HubScene current = roots[i].GetComponent(Il2CppType.Of<HubScene>())?.TryCast<HubScene>();
                    if (current == null) continue;
                    if (found != null) throw new InvalidOperationException("Loaded custom menu has multiple scene owners");
                    found = current;
                }
                if (found == null) throw new InvalidOperationException("Loaded custom menu root is unavailable");
                CheckDataOwner(found);
                _targetScene = instance; _target = found; _loaded = true;
            }
            catch (Exception error) { _operationError = error; }
        }

        private void OnUnloaded(Scene scene)
        {
            if (_disposed) return;
            if (scene.IdentityKey() == _sourceHandle) _sourceUnloaded = true;
            if (scene.IdentityKey() == _watchedHandle) _watchedUnloaded = true;
        }
        private void CheckOperation()
        {
            if (_operationError != null) throw _operationError;
            if (Time.realtimeSinceStartupAsDouble > _operationDeadline)
                throw new TimeoutException("Custom menu lifecycle did not complete; no readiness was inferred");
        }
        private void CheckSource()
        {
            if (_source == null || _source.GetInstanceID() != _sourceInstance || _source.gameObject.scene.IdentityKey() != _sourceHandle ||
                !string.Equals(_source.gameObject.scene.name, _sourceName, StringComparison.Ordinal) || !_source.gameObject.scene.isLoaded)
                throw new InvalidOperationException("Custom reload source changed");
        }
        private void CheckTarget()
        {
            if (_target == null || !_targetScene.Scene.isLoaded || _target.gameObject.scene.IdentityKey() != _targetScene.Scene.IdentityKey())
                throw new InvalidOperationException("Custom reload target changed");
            CheckDataOwner(_target);
        }
        private void CheckDataOwner(HubScene target)
        {
            var data = target.dataAccess;
            if (data?.SongData?.Pointer != _data.SongData.Pointer || data?.PackData?.Pointer != _data.PackData.Pointer ||
                data?.DynamicStringMapping?.Pointer != _data.DynamicStringMapping.Pointer)
                throw new InvalidOperationException("Loaded custom menu uses a different native library owner");
        }
        private void CheckAdmission()
        {
            if (_admission == null || !_admission())
                throw new InvalidOperationException("LinkPlay admission changed before leaving the old menu");
        }
        private bool HubPrepared() => _target != null && _target.gameObject.activeInHierarchy &&
            !_target.DisableInputEvents && InputContains(_target) &&
            _target.musicPlayButton != null && _target.musicPlayButton.gameObject.activeInHierarchy &&
            _target.characterContainer != null && _target.characterContainer.gameObject.activeInHierarchy;
        private bool HubOwnsInput(bool skipOwnedCore)
#if LAYER_CANVAS
        {
            if (!HubPrepared()) return false;
            var input = InputManager.Instance;
            var owner = input?.GetCurrentInputReceiverHead(true);
            if (owner == null) return false;
            if (skipOwnedCore && _locked && owner.Pointer == _core.Pointer)
            {
                var stack = input.inputOwnershipStack;
                if (stack == null || input.inputOwnershipStackHead >= stack.Length) return false;
                for (int i = input.inputOwnershipStackHead; i >= 0; i--)
                {
                    owner = stack[i]?.Owner;
                    if (owner != null && owner.Pointer != _core.Pointer && !LayerSettingsInput.Shared(owner)) break;
                }
            }
            return owner != null && !owner.DisableInputEvents &&
                (owner.Pointer == _target.Pointer || owner.transform.IsChildOf(_target.transform));
        }
        private void Lock()
        {
            if (_locked) return;
            if (_core == null || CoreScene.IfceRef0403?.Pointer != _core.Pointer)
                throw new InvalidOperationException("Custom reload Core owner changed");
            CoreScene.IfceRef0404 = true; InputManager.Instance.TakeInputControl(_core);
#else
        {
            if (!HubPrepared()) return false;
            var input = InputManager.Instance;
            if (input?.inputOwnershipStack == null) return false;
            int head = input.inputOwnershipStackHead;
            if (head < 0 || head >= input.inputOwnershipStack.Length) return false;
            for (int i = head; i >= 0; i--)
            {
                InputReceiver owner = input.inputOwnershipStack[i]?.Owner;
                if (owner == null) return false;
                if (skipOwnedCore && _locked && owner.Pointer == _core.Pointer) continue;
                if (!owner.gameObject.activeInHierarchy || owner.DisableInputEvents) return false;
                return owner.Pointer == _target.Pointer || owner.transform.IsChildOf(_target.transform) ||
                    _core.UiModal != null && owner.Pointer == _core.UiModal.Pointer;
            }
            return false;
        }
        private void Lock()
        {
            if (_locked) return;
            if (_core == null || CoreScene.IfceRef0084?.Pointer != _core.Pointer)
                throw new InvalidOperationException("Custom reload Core owner changed");
            CoreScene.IfceRef0184 = true; InputManager.Instance.TakeInputControl(_core);
#endif
            _core.DisableInputEvents = true;
            InputManager.CursorLockMode = (InputManager.CursorMode)0; _locked = true;
        }
        private void Unlock()
        {
            if (!_locked) return;
            InputManager.Instance.ReleaseInputControl(_core);
#if LAYER_CANVAS
            _core.DisableInputEvents = false; CoreScene.IfceRef0404 = false; _locked = false;
#else
            _core.DisableInputEvents = false; CoreScene.IfceRef0184 = false; _locked = false;
#endif
        }
        private void RestoreUploadSlice()
        { if (_uploadChanged) { QualitySettings.asyncUploadTimeSlice = _uploadSlice; _uploadChanged = false; } }

        internal static bool InputHeadIs(InputReceiver owner)
        {
            var input = InputManager.Instance;
            if (input == null || owner == null || input.inputOwnershipStack == null) return false;
            int head = input.inputOwnershipStackHead;
            return head >= 0 && head < input.inputOwnershipStack.Length &&
                input.inputOwnershipStack[head]?.Owner?.Pointer == owner.Pointer;
        }
        internal static bool InputContains(InputReceiver owner)
        {
            var input = InputManager.Instance;
            if (input == null || owner == null || input.inputOwnershipStack == null) return false;
            int head = input.inputOwnershipStackHead;
            if (head < -1 || head >= input.inputOwnershipStack.Length) throw new InvalidOperationException("Input stack bounds are invalid");
            for (int i = 0; i <= head; i++) if (input.inputOwnershipStack[i]?.Owner?.Pointer == owner.Pointer) return true;
            return false;
        }
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true; (_routine as IDisposable)?.Dispose(); RestoreUploadSlice();
            if (_unloaded != null) SceneManager.remove_sceneUnloaded(_unloaded);
            _unloaded = null;
            // A failed unresolved native operation must retain its closures until
            // the callback is finished. It is not treated as a successful unlock.
            if (Completed) { Unlock(); _callbacks.Clear(); }
        }
    }
}
