using System;
#if MELONLOADER
using Il2Cpp_g;
#elif BEPINEX
using _g;
#endif
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace InFalsusChartExt
{
    internal enum CustomSceneOperationPhase { Prepared, DispatchAttempted, Pending, Succeeded, Failed, Unresolved }

    /// <summary>Complete target-only copy of native registered-scene unload and completion bookkeeping.</summary>
    internal sealed class OwnedCustomLibrarySceneUnload
    {
        private readonly _YE _manager;
        private readonly IntPtr _scenes, _inflight;
        private readonly string _key;
        private readonly int _sceneHandle;
        private readonly SceneInstance _registered;
        private readonly CustomLibrarySceneHandleField _slot;
        private AsyncOperationHandle<SceneInstance> _operation;
        private bool _releaseAttempted;
        internal CustomSceneOperationPhase Phase { get; private set; }
        internal bool IsUnresolved => Phase is CustomSceneOperationPhase.DispatchAttempted or
            CustomSceneOperationPhase.Pending or CustomSceneOperationPhase.Unresolved;

        internal OwnedCustomLibrarySceneUnload(string key, int sceneHandle)
        {
            _manager = _YE._gPA ?? throw new InvalidOperationException("Scene manager is unavailable");
            _key = key; _sceneHandle = sceneHandle;
            if (_manager._GPA == null || _manager._hPA == null)
                throw new InvalidOperationException("Registered scene containers are unavailable");
            _scenes = _manager._GPA.Pointer; _inflight = _manager._hPA.Pointer;
            _slot = new CustomLibrarySceneHandleField(_manager);
            CheckContainers();
            if (_manager._HPA != null || _manager._hPA.Contains(key) || _slot.Read().IsValid())
                throw new InvalidOperationException("Another scene operation is active");
            if (!_manager._GPA.ContainsKey(key) || (_registered = _manager._GPA[key]) == null ||
                _registered.Scene.handle != sceneHandle || !_registered.Scene.isLoaded)
                throw new InvalidOperationException("Registered menu scene identity differs from reload source");
        }

        internal bool Advance()
        {
            if (Phase == CustomSceneOperationPhase.Succeeded) return true;
            if (Phase is CustomSceneOperationPhase.Failed or CustomSceneOperationPhase.Unresolved)
                throw new InvalidOperationException("Failed scene unload cannot be repeated");
            CheckContainers();
            if (Phase == CustomSceneOperationPhase.Prepared)
            {
                if (_manager._HPA != null || _manager._hPA.Contains(_key) || _slot.Read().IsValid())
                    throw new InvalidOperationException("Scene operation changed before unload dispatch");
                CheckRegistered();
                // Retain this operation until we have observed its terminal status.
                // This replaces the native auto-release completion callback only
                // in this independent transaction. The scene is not released twice.
                Phase = CustomSceneOperationPhase.DispatchAttempted;
                try
                {
                    _operation = Addressables.UnloadSceneAsync(_registered, UnloadSceneOptions.UnloadAllEmbeddedSceneObjects, false);
                    if (_operation == null || !_operation.IsValid())
                        throw new InvalidOperationException("Unload dispatch returned no valid operation");
                    _slot.Write(_operation);
                    if (!_manager._hPA.Add(_key)) throw new InvalidOperationException("Unload in-flight owner already exists");
                    Phase = CustomSceneOperationPhase.Pending;
                }
                catch { Phase = CustomSceneOperationPhase.Unresolved; throw; }
            }
            try
            {
                CheckContainers();
                if (_operation == null || !_operation.IsValid() || !_slot.Read().Equals(_operation) ||
                    !_manager._hPA.Contains(_key))
                    throw new InvalidOperationException("Pending unload operation owner changed");
                if (!_operation.IsDone) return false;
                bool success = _operation.Status == AsyncOperationStatus.Succeeded;
                string reason = success ? null : _operation.OperationException?.ToString();
                // Native _sdA: clear slot, remove in-flight key, then remove
                // registration only on success; leave registration on failure.
                CheckRegistered();
                _slot.Clear(_operation);
                if (!_manager._hPA.Remove(_key)) throw new InvalidOperationException("Unload in-flight removal failed");
                if (success && !_manager._GPA.Remove(_key))
                    throw new InvalidOperationException("Unloaded scene registration removal failed");
                ReleaseOnce();
                Phase = success ? CustomSceneOperationPhase.Succeeded : CustomSceneOperationPhase.Failed;
                if (!success) throw new InvalidOperationException("Custom menu unload operation failed: " + reason);
                return true;
            }
            catch
            {
                if (Phase != CustomSceneOperationPhase.Failed) Phase = CustomSceneOperationPhase.Unresolved;
                throw;
            }
        }

        private void CheckContainers()
        {
            if (_YE._gPA?.Pointer != _manager.Pointer || _manager._GPA?.Pointer != _scenes ||
                _manager._hPA?.Pointer != _inflight)
                throw new InvalidOperationException("Native scene manager containers changed");
        }
        private void CheckRegistered()
        {
            if (!_manager._GPA.ContainsKey(_key) || _manager._GPA[_key]?.Scene.handle != _sceneHandle)
                throw new InvalidOperationException("Registered unload scene owner changed");
        }
        private void ReleaseOnce()
        {
            if (_releaseAttempted) throw new InvalidOperationException("Unload operation release already attempted");
            _releaseAttempted = true;
            _operation.Release();
        }
    }
}
