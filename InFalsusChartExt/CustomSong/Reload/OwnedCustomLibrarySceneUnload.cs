using System;
#if MELONLOADER
using IfceRef0090;
#elif BEPINEX
using IfceRef0091;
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
        private readonly IfceRef0092 _manager;
        private readonly IntPtr _scenes, _inflight;
        private readonly string _key;
        private readonly SceneKey _sceneHandle;
        private readonly SceneInstance _registered;
        private readonly CustomLibrarySceneHandleField _slot;
        private AsyncOperationHandle<SceneInstance> _operation;
        private bool _releaseAttempted;
        internal CustomSceneOperationPhase Phase { get; private set; }
        internal bool IsUnresolved => Phase is CustomSceneOperationPhase.DispatchAttempted or
            CustomSceneOperationPhase.Pending or CustomSceneOperationPhase.Unresolved;

        internal OwnedCustomLibrarySceneUnload(string key, SceneKey sceneHandle)
        {
            _manager = IfceRef0092.IfceRef0093 ?? throw new InvalidOperationException("Scene manager is unavailable");
            _key = key; _sceneHandle = sceneHandle;
            if (_manager.IfceRef0219 == null || _manager.IfceRef0220 == null)
                throw new InvalidOperationException("Registered scene containers are unavailable");
            _scenes = _manager.IfceRef0219.Pointer; _inflight = _manager.IfceRef0220.Pointer;
            _slot = new CustomLibrarySceneHandleField(_manager);
            CheckContainers();
            if (_manager.IfceRef0094 != null || _manager.IfceRef0220.Contains(key) || _slot.Read().IsValid())
                throw new InvalidOperationException("Another scene operation is active");
            if (!_manager.IfceRef0219.ContainsKey(key) || (_registered = _manager.IfceRef0219[key]) == null ||
                _registered.Scene.IdentityKey() != sceneHandle || !_registered.Scene.isLoaded)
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
                if (_manager.IfceRef0094 != null || _manager.IfceRef0220.Contains(_key) || _slot.Read().IsValid())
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
                    if (!_manager.IfceRef0220.Add(_key)) throw new InvalidOperationException("Unload in-flight owner already exists");
                    Phase = CustomSceneOperationPhase.Pending;
                }
                catch { Phase = CustomSceneOperationPhase.Unresolved; throw; }
            }
            try
            {
                CheckContainers();
                if (_operation == null || !_operation.IsValid() || !_slot.Read().Equals(_operation) ||
                    !_manager.IfceRef0220.Contains(_key))
                    throw new InvalidOperationException("Pending unload operation owner changed");
                if (!_operation.IsDone) return false;
                bool success = _operation.Status == AsyncOperationStatus.Succeeded;
                string reason = success ? null : _operation.OperationException?.ToString();
                // Native _sdA: clear slot, remove in-flight key, then remove
                // registration only on success; leave registration on failure.
                CheckRegistered();
                _slot.Clear(_operation);
                if (!_manager.IfceRef0220.Remove(_key)) throw new InvalidOperationException("Unload in-flight removal failed");
                if (success && !_manager.IfceRef0219.Remove(_key))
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
            if (IfceRef0092.IfceRef0093?.Pointer != _manager.Pointer || _manager.IfceRef0219?.Pointer != _scenes ||
                _manager.IfceRef0220?.Pointer != _inflight)
                throw new InvalidOperationException("Native scene manager containers changed");
        }
        private void CheckRegistered()
        {
            if (!_manager.IfceRef0219.ContainsKey(_key) || _manager.IfceRef0219[_key]?.Scene.IdentityKey() != _sceneHandle)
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
