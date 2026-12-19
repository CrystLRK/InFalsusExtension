using System;
#if MELONLOADER
using IfceRef0090;
#elif BEPINEX
using IfceRef0091;
#endif
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace InFalsusChartExt
{
    /// <summary>Keep the native load request intact; observe real completion without unsupported struct callbacks.</summary>
    internal sealed class OwnedCustomLibrarySceneLoad
    {
        private readonly IfceRef0092 _manager;
        private readonly IntPtr _scenes, _inflight;
        private readonly string _key;
        private readonly IfceRef0218 _request;
        private readonly CustomLibrarySceneHandleField _slot;
        private readonly AsyncOperationHandle<SceneInstance> _previous;
        private bool _releaseAttempted;
        private AsyncOperationHandle<SceneInstance> _operation;
        internal CustomSceneOperationPhase Phase { get; private set; }
        internal SceneInstance Result { get; private set; }
        internal bool IsUnresolved => Phase is CustomSceneOperationPhase.DispatchAttempted or
            CustomSceneOperationPhase.Pending or CustomSceneOperationPhase.Unresolved;

        internal OwnedCustomLibrarySceneLoad(string key)
        {
            _manager = IfceRef0092.IfceRef0093 ?? throw new InvalidOperationException("Scene manager is unavailable");
            if (_manager.IfceRef0219 == null || _manager.IfceRef0220 == null)
                throw new InvalidOperationException("Native scene containers are unavailable");
            _scenes = _manager.IfceRef0219.Pointer; _inflight = _manager.IfceRef0220.Pointer; _key = key;
            CheckVacant();
            _slot = new CustomLibrarySceneHandleField(_manager, "IfceLookup0105");
            _previous = _slot.Read();
            // _TdA explicitly allows this optional completion delegate to be null.
            // Native _BZA and its own completion still finish the original request.
            _request = new IfceRef0218(key, null);
        }

        internal bool Advance()
        {
            if (Phase == CustomSceneOperationPhase.Succeeded) return true;
            if (Phase is CustomSceneOperationPhase.Failed or CustomSceneOperationPhase.Unresolved)
                throw new InvalidOperationException("Failed scene load cannot be repeated");
            CheckContainers();
            if (Phase == CustomSceneOperationPhase.Prepared)
            {
                CheckVacant(); Phase = CustomSceneOperationPhase.DispatchAttempted;
                try { _manager.IfceRef0221(_request); Phase = CustomSceneOperationPhase.Pending; }
                catch (Exception error)
                {
                    Phase = CustomSceneOperationPhase.Unresolved;
                    // A synchronous native failure may already have cleared its
                    // request. Reconcile only an actual new, completed failed handle.
                    var failed = _slot.Read();
                    if (_manager.IfceRef0094 == null && failed.IsValid() && !failed.Equals(_previous) &&
                        failed.IsDone && failed.Status == AsyncOperationStatus.Failed)
                    { _operation = failed; FinishFailure(error); }
                    throw;
                }
            }
            try
            {
                var current = _manager.IfceRef0094;
                if (current != null && current.Pointer != _request.Pointer)
                    throw new InvalidOperationException("Another native load request took ownership");
                // _iPA remains the actual load handle after _TdA clears _HPA.
                var handle = _slot.Read();
                if (_operation == null)
                {
                    if (handle == null || !handle.IsValid() || handle.Equals(_previous))
                        throw new InvalidOperationException("Submitted scene load has no valid operation");
                    _operation = handle;
                }
                if (!_operation.IsValid() || handle == null || !handle.Equals(_operation))
                    throw new InvalidOperationException("Native load operation changed");
                if (!_operation.IsDone) return false;
                if (_operation.Status != AsyncOperationStatus.Succeeded)
                {
                    // Native _tdA clears _HPA on failure before throwing.
                    if (current != null) return false;
                    FinishFailure(new InvalidOperationException("Custom menu load failed: " + _operation.OperationException));
                }
                // Preserve the scene immediately for safe recovery if native
                // bookkeeping or the later root/component check fails.
                Result ??= _operation.Result;
                if (Result == null || !Result.Scene.IsValid() || !Result.Scene.isLoaded)
                    throw new InvalidOperationException("Successful load has no live scene");
                if (current != null || _manager.IfceRef0220.Contains(_key)) return false;
                if (!_manager.IfceRef0219.ContainsKey(_key)) return false;
                SceneInstance registered = _manager.IfceRef0219[_key];
                if (registered == null || registered.Scene.handle != Result.Scene.handle)
                    throw new InvalidOperationException("Completed scene load registration differs from its operation");
                Phase = CustomSceneOperationPhase.Succeeded;
                return true;
            }
            catch
            {
                if (Phase != CustomSceneOperationPhase.Failed) Phase = CustomSceneOperationPhase.Unresolved;
                throw;
            }
        }
        private void FinishFailure(Exception original)
        {
            // A failed operation is no longer owned by a native request or a
            // registered scene. Transfer only this abandoned reference, never a
            // successful scene's load handle, to bounded failure cleanup.
            if (_manager.IfceRef0094 != null || _manager.IfceRef0219.ContainsKey(_key) ||
                !_slot.Read().Equals(_operation) || !_operation.IsDone)
                throw new AggregateException(original, new InvalidOperationException("Failed native load still has another owner"));
            try
            {
                _slot.Clear(_operation);
                if (_manager.IfceRef0220.Contains(_key) && !_manager.IfceRef0220.Remove(_key))
                    throw new InvalidOperationException("Failed load in-flight removal failed");
                if (_releaseAttempted) throw new InvalidOperationException("Failed load release already attempted");
                _releaseAttempted = true; _operation.Release();
                Phase = CustomSceneOperationPhase.Failed;
            }
            catch (Exception cleanup)
            {
                Phase = CustomSceneOperationPhase.Unresolved;
                throw new AggregateException("Native load failure cleanup did not complete", original, cleanup);
            }
            throw original;
        }
        private void CheckVacant()
        {
            CheckContainers();
            if (_manager.IfceRef0094 != null || _manager.IfceRef0220.Contains(_key) || _manager.IfceRef0219.ContainsKey(_key))
                throw new InvalidOperationException("Target menu scene already exists or is in flight");
        }
        private void CheckContainers()
        {
            if (IfceRef0092.IfceRef0093?.Pointer != _manager.Pointer || _manager.IfceRef0219?.Pointer != _scenes ||
                _manager.IfceRef0220?.Pointer != _inflight)
                throw new InvalidOperationException("Native scene manager containers changed");
        }
    }
}
