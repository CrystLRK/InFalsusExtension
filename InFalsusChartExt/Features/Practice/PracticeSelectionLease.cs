using System;
using System.Runtime.InteropServices;
using InFalsusChartExt.CustomSong.Audio;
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
    /// <summary>Owns the selection-side input lease for one practice visit.</summary>
    internal sealed class PracticeSelectionLease : IDisposable
    {
        private readonly SongSelectScene _selection;
        private readonly InputManager _input;
        private readonly SceneKey _sourceHandle;
        private GameObject _root;
        private UIModalStandalone _gate;
        private bool _claimed;
        private IntPtr _previewOwner;
        private IntPtr _previewChannel;
        private IntPtr _previewSound;

        private PracticeSelectionLease(SongSelectScene selection, InputManager input)
        {
            _selection = selection;
            _input = input;
            _sourceHandle = selection.gameObject.scene.IdentityKey();
        }

        internal static SongSelectScene CurrentSelection()
        {
            var input = InputManager.Instance;
#if LAYER_CANVAS
            return input == null ? null : input.GetCurrentInputReceiverHead(false)?.TryCast<SongSelectScene>();
#else
            return input == null ? null : input.GetCurrentInputReceiverHead()?.TryCast<SongSelectScene>();
#endif
        }

        internal static PracticeSelectionLease Take(SongSelectScene selection)
        {
            var input = InputManager.Instance;
            if (input == null || selection == null || selection.DisableInputEvents ||
#if LAYER_CANVAS
                input.GetCurrentInputReceiverHead(false)?.Pointer != selection.Pointer)
#else
                input.GetCurrentInputReceiverHead()?.Pointer != selection.Pointer)
#endif
                return null;

            var lease = new PracticeSelectionLease(selection, input);
            bool accepted = false;
            try
            {
                lease._root = new GameObject("IFCE Practice input");
                lease._root.transform.SetParent(selection.transform, false);
                // Awake deactivates the new instance; no serialized modal content is invoked.
                lease._gate = lease._root.AddComponent<UIModalStandalone>();
                lease._root.SetActive(true);
                lease._gate.DisableInputEvents = true;
                input.TakeInputControl(lease._gate);
                lease._claimed = true;
                if (!lease.IsCurrent)
                    return null;
                lease.MaintainPreviewPause();
                accepted = true;
                return lease;
            }
            finally
            {
                if (!accepted)
                    lease.Dispose();
            }
        }

        internal bool IsCurrent => _gate != null && SourceAlive && _input != null &&
            InputManager.Instance?.Pointer == _input.Pointer &&
#if LAYER_CANVAS
            _input.GetCurrentInputReceiverHead(false)?.Pointer == _gate.Pointer;
#else
            _input.GetCurrentInputReceiverHead()?.Pointer == _gate.Pointer;
#endif

        private bool SourceAlive => _selection != null && _selection.gameObject.activeInHierarchy &&
            _selection.gameObject.scene.isLoaded && _selection.gameObject.scene.IdentityKey() == _sourceHandle;

        internal void MaintainPreviewPause()
        {
            var controller = _selection.IfceRef0089;
            if (controller == null)
                return;
            IntPtr channel = controller.IfceRef0329;
            if (channel == IntPtr.Zero || FmodGetCurrentSound(channel, out var sound) != 0 ||
                sound == IntPtr.Zero || sound != controller.IfceRef0330)
                return;
            if (controller.Pointer == _previewOwner && channel == _previewChannel && sound == _previewSound)
                return;

            if (FmodExports.GetPaused(channel, out int paused) != 0 || paused != 0 ||
                FmodExports.SetPaused(channel, true) != 0)
                return;
            _previewOwner = controller.Pointer;
            _previewChannel = channel;
            _previewSound = sound;
        }

        private void RestorePreview()
        {
            if (_previewChannel == IntPtr.Zero || !SourceAlive)
                return;
            var controller = _selection.IfceRef0089;
            if (controller == null || controller.Pointer != _previewOwner ||
                controller.IfceRef0329 != _previewChannel || controller.IfceRef0330 != _previewSound ||
                FmodGetCurrentSound(_previewChannel, out var sound) != 0 || sound != _previewSound)
                return;
            FmodExports.SetPaused(_previewChannel, false);
        }

        public void Dispose()
        {
            try
            {
                RestorePreview();
            }
            finally
            {
                _previewChannel = IntPtr.Zero;
                try
                {
                    if (_claimed && _gate != null && _input != null && InputManager.Instance?.Pointer == _input.Pointer)
                        _input.ReleaseInputControl(_gate);
                }
                finally
                {
                    _claimed = false;
                    if (_root != null)
                        UnityEngine.Object.Destroy(_root);
                    _root = null;
                    _gate = null;
                }
            }
        }

        [DllImport("fmodstudio.dll", EntryPoint = "FMOD_Channel_GetCurrentSound", ExactSpelling = true,
            CallingConvention = CallingConvention.Cdecl)]
        private static extern int FmodGetCurrentSound(IntPtr channel, out IntPtr sound);
    }
}
