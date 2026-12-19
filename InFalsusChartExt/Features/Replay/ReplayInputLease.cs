using System;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Common;
#elif BEPINEX
using ifapp.Game.Input;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
#endif

namespace InFalsusChartExt
{
    internal sealed class ReplayInputLease : IDisposable
    {
        private readonly InputManager _input;
        private readonly InputReceiver _source;
        private readonly SceneKey _scene;
        private GameObject _root;
        private UIModalStandalone _gate;
        private bool _claimed;

        private ReplayInputLease(InputManager input, InputReceiver source)
        {
            _input = input;
            _source = source;
            _scene = source.gameObject.scene.IdentityKey();
        }

#if LAYER_CANVAS
        private LayerSettingsInput _library;
#endif
        internal bool IsCurrent =>
#if LAYER_CANVAS
            _library != null ? _library.ModalCurrent :
#endif
            _gate != null && _source != null &&
            _source.gameObject.activeInHierarchy && _source.gameObject.scene.IdentityKey() == _scene &&
            _source.gameObject.scene.isLoaded && _input != null &&
            InputManager.Instance?.Pointer == _input.Pointer &&
#if LAYER_CANVAS
            _input.GetCurrentInputReceiverHead(true)?.Pointer == _gate.Pointer;
#else
            _input.GetCurrentInputReceiverHead()?.Pointer == _gate.Pointer;
#endif

        internal static ReplayInputLease TakeForLibrary(InputReceiver settings)
#if LAYER_CANVAS
        {
            if (!LayerSettingsInput.Shared(settings)) return null;
            var lease = new ReplayInputLease(InputManager.Instance, settings);
            lease._library = LayerSettingsInput.Create(null);
            if (lease._library?.ModalCurrent == true) return lease;
            lease.Dispose();
            return null;
        }
#else
            => Take(settings, settings);
#endif

        internal static ReplayInputLease TakeForPracticePause(GameScene scene)
            => Take(scene, scene.pauseLayer);

        internal static ReplayInputLease TakeForWatch(GameScene scene)
        {
            if (scene == null || scene.enabled || GameScene.IfceRef0034?.Pointer != scene.Pointer)
                return null;
            // GameScene.OnDisable has already removed its input registration.
            // The game core or the input manager's base entry can remain.
            // An existing menu must keep its own input.
            var input = InputManager.Instance;
#if LAYER_CANVAS
            var owner = input?.GetCurrentInputReceiverHead(true);
            return owner != null && (owner.Pointer == input.Pointer || owner.Pointer == CoreScene.IfceRef0403?.Pointer)
#else
            var owner = input?.GetCurrentInputReceiverHead();
            return owner != null && (owner.Pointer == input.Pointer || owner.Pointer == CoreScene.IfceRef0084?.Pointer)
#endif
                ? Take(scene, owner) : null;
        }

        internal static ReplayInputLease TakeForSceneTransfer()
        {
#if LAYER_CANVAS
            var core = CoreScene.IfceRef0403;
            var input = InputManager.Instance;
            var owner = input?.GetCurrentInputReceiverHead(true);
#else
            var core = CoreScene.IfceRef0084;
            var input = InputManager.Instance;
            var owner = input?.GetCurrentInputReceiverHead();
#endif
            return core != null && owner != null && (owner.Pointer == input.Pointer || owner.Pointer == core.Pointer)
                ? Take(core, owner) : null;
        }

        private static ReplayInputLease Take(InputReceiver source, InputReceiver currentOwner)
        {
            var input = InputManager.Instance;
            if (source == null || !source.gameObject.activeInHierarchy || input == null || currentOwner == null ||
#if LAYER_CANVAS
                currentOwner.DisableInputEvents || input.GetCurrentInputReceiverHead(true)?.Pointer != currentOwner.Pointer)
#else
                currentOwner.DisableInputEvents || input.GetCurrentInputReceiverHead()?.Pointer != currentOwner.Pointer)
#endif
                return null;

            var lease = new ReplayInputLease(input, source);
            bool accepted = false;
            try
            {
                lease._root = new GameObject("IFCE Replay Input");
                lease._root.transform.SetParent(source.transform, false);
                lease._gate = lease._root.AddComponent<UIModalStandalone>();
                lease._root.SetActive(true);
                lease._gate.DisableInputEvents = true;
                input.TakeInputControl(lease._gate);
                lease._claimed = true;
                accepted = lease.IsCurrent && !input.IsAllInputEnabled();
                return accepted ? lease : null;
            }
            finally
            {
                if (!accepted)
                    lease.Dispose();
            }
        }

        public void Dispose()
        {
            try
            {
#if LAYER_CANVAS
                _library?.Dispose();
                _library = null;
#endif
                if (_claimed && _gate != null && _input != null && InputManager.Instance?.Pointer == _input.Pointer)
                    _input.ReleaseInputControl(_gate);
            }
            finally
            {
                _claimed = false;
                _gate = null;
                if (_root != null)
                    UnityEngine.Object.Destroy(_root);
                _root = null;
            }
        }
    }
}
