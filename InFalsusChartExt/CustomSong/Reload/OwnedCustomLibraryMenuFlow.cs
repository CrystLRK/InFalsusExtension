using System;
using System.Collections;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using InFalsusChartExt.CustomSong.Install;
#if MELONLOADER
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Settings;
using Il2Cpp_g;
using Il2Cpp_d;
using SceneNotice = Il2Cpp_j._Of;
using Triangle = Il2Cpp.GenericTriangleTransition;
#elif BEPINEX
using ifapp.Game.Input;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Settings;
using _g;
using _d;
using SceneNotice = _j._Of;
using Triangle = global::GenericTriangleTransition;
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
        private readonly int _sourceHandle, _sourceInstance;
        private readonly string _sourceName, _sourceKey;
        private readonly CoreScene _core;
        private readonly UiSettingsLayer _settings;
        private readonly Il2Cppifapp.Game.Data.DataAccess _data;
        private readonly Func<IEnumerator> _afterUnload;
        private readonly Action _commit;
        private readonly Func<bool> _cleanupReady;
        private readonly List<object> _callbacks = new();
        private UnityAction<Scene> _unloaded;
        private IEnumerator _routine;
        private bool _sourceUnloaded, _unloadComplete, _locked, _disposed;
        private int _watchedHandle;
        private bool _watchedUnloaded;
        private Exception _operationError;
        private double _operationDeadline;
        private int _uploadSlice;
        private bool _uploadChanged;
        private SongSelectScene _target;
        private SceneInstance _targetScene;
        private bool _loaded;
        private _yE _loadRequest;
        private AsyncOperationHandle<SceneInstance> _loadHandle;
        private bool _haveLoadHandle;
        private bool _hasTargetScene;
        private bool _loadSubmitted, _loadFinished;
        private long _operationGeneration;
        internal bool Completed { get; private set; }
        internal Exception Error { get; private set; }
        internal bool HasLeftSource => _sourceUnloaded;
        internal bool Recovering { get; private set; }
        internal bool TargetUnloaded => _target == null || _watchedUnloaded;

        internal OwnedCustomLibraryMenuFlow(Component source, UiSettingsLayer settings,
            Func<IEnumerator> afterUnload, Func<bool> cleanupReady, Action commit)
        {
            if (source is not SongSelectScene && source is not HubScene)
                throw new InvalidOperationException("Unsupported custom reload settings source");
            _source = source; _settings = settings;
            _data = (source as SongSelectScene)?.dataAccess ?? (source as HubScene)?.dataAccess;
            if (_data?.SongData == null || _data.PackData == null || _data.DynamicStringMapping == null)
                throw new InvalidOperationException("Custom menu data owners are unavailable");
            var scene = source.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Custom reload source is not loaded");
            _sourceHandle = scene.handle; _sourceName = scene.name; _sourceInstance = source.GetInstanceID();
            _sourceKey = source is SongSelectScene ? "SongSelectScene" : "HubScene";
            _core = CoreScene._c ?? throw new InvalidOperationException("Core scene is unavailable");
            _afterUnload = afterUnload; _cleanupReady = cleanupReady; _commit = commit;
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

        private IEnumerator Run()
        {
            CheckSource();
            if (_settings == null || !_settings.gameObject.activeInHierarchy)
                throw new InvalidOperationException("Custom reload settings owner is no longer active");
            // Complete _hG close wrapper: start its native close tween, invoke
            // and consume the exact saved close callback; then wait for OnDisable.
            _settings._iG();
            _settings._xI?.Invoke();
            _settings._xI = null;
            while (_settings.gameObject.activeInHierarchy || InputContains(_settings) || InputContains(_settings.gameplayPanel))
            { CheckSource(); yield return null; }
            Lock();
            _core.UiTextToolTip._MH();
            var audio = _YE._gPA._a;
            if (audio != null) Il2Cpp_J._zf._psA._QFA(audio, 0, 0.5);
            _core.genericTriangleTransition.TimeMultiplier = 0.85f;
            while ((int)_core.genericTriangleTransition._e() != 0) yield return null;
            _core.genericTriangleTransition._F((Triangle._C)0);
            Il2Cpp_J._zf._psA._oFA((Il2Cpp_J._fg)50, (Il2Cpp_J._IF._jF)8, 1);
            while ((int)_core.genericTriangleTransition._e() != 2) yield return null;
            audio = _YE._gPA._a;
            if (audio != null) { Il2Cpp_J._zf._psA._ZFA(ref audio); _YE._gPA._a = null; }
            _core.UiModal._VtA();
            var saved = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<Il2Cpp_K._rH>>(
                new Action<Il2Cpp_K._rH>(_ => { }));
            _callbacks.Add(saved); Il2Cpp_K._NH._CEb._SoA(saved);
            _uploadSlice = QualitySettings.asyncUploadTimeSlice;
            QualitySettings.asyncUploadTimeSlice = 33; _uploadChanged = true;
            IEnumerator unload = Unload(_sourceKey, _sourceHandle);
            using IDisposable unloadCleanup = unload as IDisposable;
            while (unload.MoveNext()) yield return null;
            while (!_sourceUnloaded || !_cleanupReady()) { CheckOperation(); yield return null; }
            IEnumerator publication = _afterUnload();
            using IDisposable publicationCleanup = publication as IDisposable;
            while (publication.MoveNext()) yield return null;
            _wC._Bs();
            IEnumerator load = Load();
            using IDisposable loadCleanup = load as IDisposable;
            while (load.MoveNext()) yield return null;
            IEnumerator reveal = Reveal();
            using IDisposable revealCleanup = reveal as IDisposable;
            while (reveal.MoveNext()) yield return null;
            _commit();
        }

        private IEnumerator Load()
        {
            _loaded = false; _target = null; _operationError = null; _haveLoadHandle = false;
            _loadSubmitted = false; _loadFinished = false;
            _hasTargetScene = false;
            long operation = checked(++_operationGeneration);
            _operationDeadline = Time.realtimeSinceStartupAsDouble + 60;
            var callback = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<SceneInstance>>(
                new Action<SceneInstance>(instance => OnLoaded(instance, operation)));
            _callbacks.Add(callback);
            _loadRequest = new _yE("SongSelectScene", callback);
            _loadSubmitted = true;
            _YE._gPA._SdA(_loadRequest);
            while (!_loaded)
            {
                if (_YE._gPA._HPA?.Pointer == _loadRequest.Pointer)
                { _loadHandle = _YE._gPA._iPA; _haveLoadHandle = _loadHandle.IsValid(); }
                if (_haveLoadHandle && _loadHandle.IsValid() && _loadHandle.IsDone && _loadHandle.Status == AsyncOperationStatus.Failed)
                {
                    _loadFinished = true;
                    throw new InvalidOperationException("Custom reload menu load operation failed");
                }
                CheckOperation(); yield return null;
            }
            while (!_target._DVA()) { CheckTarget(); CheckOperation(); yield return null; }
        }

        private IEnumerator Reveal()
        {
            // Retain the native transition's streaming/renderer cleanup phase.
            // No additional periodic GC or memory workaround is introduced.
            Il2Cpp_k._BG._RxA._IJA();
            UnityEngine.Scripting.GarbageCollector.GCMode = UnityEngine.Scripting.GarbageCollector.Mode.Enabled;
            Il2CppSystem.GC.Collect(); Il2CppSystem.GC.WaitForPendingFinalizers();
            RestoreUploadSlice();
            _core.runtimeRendererFeaturesAccess.ClearAllEffects();
            Il2Cpp_J._Ig sound = Il2Cpp_J._zf._psA._sFA((Il2Cpp_J._fg)51, (Il2Cpp_J._IF._jF)8);
            try
            {
                double start = Time.realtimeSinceStartupAsDouble;
                while (Time.realtimeSinceStartupAsDouble - start < 0.1000000014901161 || sound.keepWaiting) yield return null;
                _core.genericTriangleTransition._g((Triangle._C)0);
                Il2Cpp_J._zf._psA._PFA(sound._a, Il2Cpp_k._sg._A, (Il2Cpp_J._zF)0);
                while (_core.genericTriangleTransition.progress <= 1.5f) yield return null;
                _core.genericTriangleTransition._f();
            }
            finally { sound?.Dispose(); }
            CheckTarget();
            _target._eVA();
            // The native completed callback starts the root presentation. Wait
            // for its actual ready/input state, not a guessed frame count.
            while (_target.DisableInputEvents) { CheckTarget(); CheckOperation(); yield return null; }
            IEnumerator pack = OwnedCustomLibraryPackFlow.Run(_target);
            using IDisposable packCleanup = pack as IDisposable;
            while (pack.MoveNext()) { CheckTarget(); CheckOperation(); yield return null; }
            Il2Cpp_K._uG._flA(Il2Cpp_K._NH._CEb._EEb, Il2Cpp_K._NH._CEb);
            SceneNotice._nfA("SongSelectScene");
            Unlock();
            if (!InputHeadIs(_target.packSelectLayer) || _target.DisableInputEvents || CoreScene._C)
                throw new InvalidOperationException("Custom reload pack menu did not regain input ownership");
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
            if (_loadSubmitted && !_loadFinished || _haveLoadHandle && _loadHandle.IsValid() && !_loadHandle.IsDone)
                throw new InvalidOperationException("Menu load is still active; restart required for safe recovery");
            if (_hasTargetScene && _targetScene.Scene.isLoaded)
            {
                IEnumerator unload = Unload("SongSelectScene", _targetScene.Scene.handle);
                using IDisposable unloadCleanup = unload as IDisposable;
                while (unload.MoveNext()) yield return null;
                while (!_cleanupReady()) { CheckOperation(); yield return null; }
            }
            if (!_sourceUnloaded)
            {
                if (!_unloadComplete && _watchedHandle != 0)
                    throw new InvalidOperationException("Source unload is unresolved; restart required for safe recovery");
                CheckSource(); restore(); RestoreUploadSlice();
                _core.genericTriangleTransition._f(); Unlock(); yield break;
            }
            restore();
            _wC._Bs();
            IEnumerator load = Load();
            using IDisposable loadCleanup = load as IDisposable;
            while (load.MoveNext()) yield return null;
            IEnumerator reveal = Reveal();
            using IDisposable revealCleanup = reveal as IDisposable;
            while (reveal.MoveNext()) yield return null;
        }

        private IEnumerator Unload(string key, int handle)
        {
            // SceneInstance is a native 16-byte value with references, exposed as
            // a managed wrapper class. The generated generic out bridge reserves
            // only one pointer slot. Use the verified already-boxed return path.
            var scenes = _YE._gPA._GPA;
            if (scenes == null || !scenes.ContainsKey(key))
                throw new InvalidOperationException("Registered menu scene identity differs from reload source");
            SceneInstance registered = scenes[key];
            if (registered == null || registered.Scene.handle != handle)
                throw new InvalidOperationException("Registered menu scene identity differs from reload source");
            _watchedHandle = handle; _watchedUnloaded = false; _unloadComplete = false;
            long operation = checked(++_operationGeneration);
            _operationError = null; _operationDeadline = Time.realtimeSinceStartupAsDouble + 60;
            var done = DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(new Action(() =>
                { if (!_disposed && operation == _operationGeneration) _unloadComplete = true; }));
            var failed = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<AsyncOperationHandle<SceneInstance>>>(
                new Action<AsyncOperationHandle<SceneInstance>>(_ =>
                    { if (!_disposed && operation == _operationGeneration) _operationError = new InvalidOperationException("Custom menu unload failed"); }));
            _callbacks.Add(done); _callbacks.Add(failed);
            _YE._gPA._RdA(key, done, failed);
            while (!_unloadComplete || !_watchedUnloaded) { CheckOperation(); yield return null; }
        }

        private void OnLoaded(SceneInstance instance, long operation)
        {
            if (_disposed || Error != null || operation != _operationGeneration) return;
            _loadFinished = true;
            try
            {
                Scene scene = instance.Scene;
                if (!scene.IsValid() || !scene.isLoaded || scene.handle == _sourceHandle && !_sourceUnloaded)
                    throw new InvalidOperationException("Loaded custom menu scene identity is invalid");
                _targetScene = instance; _hasTargetScene = true;
                var roots = new Il2CppSystem.Collections.Generic.List<GameObject>();
                scene.GetRootGameObjects(roots);
                SongSelectScene found = null;
                for (int i = 0; i < roots.Count; i++)
                {
                    SongSelectScene current = roots[i].GetComponent(Il2CppType.Of<SongSelectScene>())?.TryCast<SongSelectScene>();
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
            if (scene.handle == _sourceHandle) _sourceUnloaded = true;
            if (scene.handle == _watchedHandle) _watchedUnloaded = true;
        }
        private void CheckOperation()
        {
            if (_operationError != null) throw _operationError;
            if (Time.realtimeSinceStartupAsDouble > _operationDeadline)
                throw new TimeoutException("Custom menu lifecycle did not complete; no readiness was inferred");
        }
        private void CheckSource()
        {
            if (_source == null || _source.GetInstanceID() != _sourceInstance || _source.gameObject.scene.handle != _sourceHandle ||
                !string.Equals(_source.gameObject.scene.name, _sourceName, StringComparison.Ordinal) || !_source.gameObject.scene.isLoaded)
                throw new InvalidOperationException("Custom reload source changed");
        }
        private void CheckTarget()
        {
            if (_target == null || !_targetScene.Scene.isLoaded || _target.gameObject.scene.handle != _targetScene.Scene.handle)
                throw new InvalidOperationException("Custom reload target changed");
            CheckDataOwner(_target);
        }
        private void CheckDataOwner(SongSelectScene target)
        {
            var data = target.dataAccess;
            if (data?.SongData?.Pointer != _data.SongData.Pointer || data?.PackData?.Pointer != _data.PackData.Pointer ||
                data?.DynamicStringMapping?.Pointer != _data.DynamicStringMapping.Pointer)
                throw new InvalidOperationException("Loaded custom menu uses a different native library owner");
        }
        private void Lock()
        {
            if (_locked) return;
            if (_core == null || CoreScene._c?.Pointer != _core.Pointer)
                throw new InvalidOperationException("Custom reload Core owner changed");
            CoreScene._C = true; InputManager.Instance.TakeInputControl(_core);
            _core.DisableInputEvents = true;
            InputManager.CursorLockMode = (InputManager.CursorMode)0; _locked = true;
        }
        private void Unlock()
        {
            if (!_locked) return;
            InputManager.Instance.ReleaseInputControl(_core);
            _core.DisableInputEvents = false; CoreScene._C = false; _locked = false;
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
