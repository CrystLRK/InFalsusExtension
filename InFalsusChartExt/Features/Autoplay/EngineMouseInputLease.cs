using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using Key = UnityEngine.InputSystem.Key;
#if MELONLOADER
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Input;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    // GameScene registers as an always-receiving owner. Substitute the
    // keyboard receiver in that list; the normal UI stack keeps its owners.
    internal sealed class EngineKeyboardInputReceiver : InputReceiver
    {
        public EngineKeyboardInputReceiver(IntPtr pointer) : base(pointer) { }

        // The interop wrapper names this property AlwaysReceiveInputEvents.
        // ClassInjector binds against the native method name, _ivA.
        public bool _ivA() => true;

        public override bool _OvA(Key key, double seconds, ref CurrentKeyboardModifiersState modifiers)
        {
            var owner = EngineMouseInputLease.KeyboardTarget(this);
            return owner != null && owner._OvA(key, seconds, ref modifiers);
        }

        public override void _fwA(Key key, double seconds, ref CurrentKeyboardModifiersState modifiers)
        {
            var owner = EngineMouseInputLease.KeyboardTarget(this);
            if (owner != null)
                owner._fwA(key, seconds, ref modifiers);
        }

        private void OnDestroy() => EngineMouseInputLease.ReceiverDestroyed(this);
    }

    internal static class EngineMouseInputLease
    {
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";
        private static InputManager _input;
        private static GameScene _scene;
        private static GameObject _root;
        private static EngineKeyboardInputReceiver _receiver;
        private static bool _displacedScene;
        private static bool _claimed;
        private static bool _registered;

        internal static bool OwnsCurrentInput
        {
            get
            {
                if (!_claimed || _receiver == null || _input == null || _scene == null ||
                    !_scene.isActiveAndEnabled || _scene.DisableInputEvents)
                    return false;
                return GameScene._xn?.Pointer == _scene.Pointer &&
                    InputManager.Instance?.Pointer == _input.Pointer;
            }
        }

        internal static GameScene KeyboardTarget(EngineKeyboardInputReceiver source)
            => OwnsCurrentInput && source.Pointer == _receiver.Pointer ? _scene : null;

        internal static void ReceiverDestroyed(EngineKeyboardInputReceiver source)
        {
            if (_receiver is not null && source.Pointer == _receiver.Pointer)
                Release(destroyRoot: false);
        }

        // A scene still preparing input leaves ENGINE waiting. Modal ownership
        // is handled by the same native input gate as for the original scene.
        internal static void Sync()
        {
            if (!AutoplayRuntime.EngineOwnsSkyInput)
            {
                Release();
                return;
            }

            var scene = GameScene._xn;
            var input = InputManager.Instance;
            if (_root is not null && (_root == null || _receiver == null || _scene == null || scene == null ||
                    _scene.Pointer != scene.Pointer || !scene.isActiveAndEnabled ||
                    input == null || _input == null || input.Pointer != _input.Pointer))
                Release();
            if (_root != null || scene == null || !scene.isActiveAndEnabled || scene.DisableInputEvents ||
                input == null)
                return;

            var profile = BuildProfile.Current;
            if (!profile.CoreAbiValidated ||
                !string.Equals(profile.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(profile.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("ENGINE cannot own mouse input for this game version.");

            if (!ContainsAlwaysReceiver(input, scene.Pointer))
                return;

            if (!_registered)
            {
#if MELONLOADER
                MelonInputRegistration.Register<EngineKeyboardInputReceiver>();
#else
                ClassInjector.RegisterTypeInIl2Cpp<EngineKeyboardInputReceiver>();
#endif
                _registered = true;
            }
            _scene = scene;
            _input = input;
            try
            {
                _root = new GameObject("IFCE Engine input");
                _root.transform.SetParent(scene.transform, false);
                _receiver = _root.AddComponent<EngineKeyboardInputReceiver>();
                if (_receiver == null || !HasExpectedDispatch(_receiver))
                    throw new InvalidOperationException("Cannot create the ENGINE input receiver with keyboard forwarding.");
                input.TakeInputControl(_receiver);
                if (!ContainsAlwaysReceiver(input, _receiver.Pointer))
                    throw new InvalidOperationException("Cannot acquire ENGINE input control.");
                _displacedScene = true;
                input.ReleaseInputControl(scene);
                if (ContainsAlwaysReceiver(input, scene.Pointer))
                    throw new InvalidOperationException("ENGINE could not release the original mouse receiver.");
                _claimed = true;
            }
            catch
            {
                Release();
                throw;
            }
        }

        private static bool HasExpectedDispatch(EngineKeyboardInputReceiver receiver)
        {
            IntPtr baseType = Il2CppClassPointerStore<InputReceiver>.NativeClassPtr;
            IntPtr receiverType = IL2CPP.il2cpp_object_get_class(receiver.Pointer);
            if (baseType == IntPtr.Zero || receiverType == IntPtr.Zero || receiverType == baseType)
                return false;

            return OverridesBaseMethod(receiver, baseType, receiverType, "_ivA", 0) &&
                OverridesBaseMethod(receiver, baseType, receiverType, "_OvA", 3) &&
                OverridesBaseMethod(receiver, baseType, receiverType, "_fwA", 3) &&
                KeepsBaseMethod(receiver, baseType, "_FwA", 5) &&
                KeepsBaseMethod(receiver, baseType, "_uwA", 5) &&
                KeepsBaseMethod(receiver, baseType, "_IXA", 4) &&
                KeepsBaseMethod(receiver, baseType, "_pvA", 2) &&
                KeepsBaseMethod(receiver, baseType, "_ZUA", 0);
        }

        private static bool OverridesBaseMethod(EngineKeyboardInputReceiver receiver, IntPtr baseType,
            IntPtr receiverType, string name, int argumentCount)
        {
            IntPtr original = IL2CPP.il2cpp_class_get_method_from_name(baseType, name, argumentCount);
            IntPtr replacement = IL2CPP.il2cpp_class_get_method_from_name(receiverType, name, argumentCount);
            return original != IntPtr.Zero && replacement != IntPtr.Zero && replacement != original &&
                IL2CPP.il2cpp_object_get_virtual_method(receiver.Pointer, original) == replacement;
        }

        private static bool KeepsBaseMethod(EngineKeyboardInputReceiver receiver, IntPtr baseType,
            string name, int argumentCount)
        {
            IntPtr method = IL2CPP.il2cpp_class_get_method_from_name(baseType, name, argumentCount);
            return method != IntPtr.Zero &&
                IL2CPP.il2cpp_object_get_virtual_method(receiver.Pointer, method) == method;
        }

        internal static void Release(bool destroyRoot = true)
        {
            var receiver = _receiver;
            var root = _root;
            var input = _input;
            var scene = _scene;
            bool displacedScene = _displacedScene;
            _claimed = false;
            _displacedScene = false;
            _receiver = null;
            _root = null;
            _input = null;
            _scene = null;
            try
            {
                if (input != null && InputManager.Instance?.Pointer == input.Pointer)
                {
                    try
                    {
                        if (receiver is not null)
                            input.ReleaseInputControl(receiver);
                    }
                    finally
                    {
                        if (displacedScene && scene != null && scene.isActiveAndEnabled &&
                            GameScene._xn?.Pointer == scene.Pointer && !ContainsAlwaysReceiver(input, scene.Pointer))
                            input.TakeInputControl(scene);
                    }
                }
            }
            finally
            {
                if (destroyRoot && root != null)
                    UnityEngine.Object.Destroy(root);
            }
        }

        internal static bool ContainsAlwaysReceiver(InputManager input, IntPtr pointer)
        {
            var owners = input.inputAlwaysReceivedStack;
            int count = input.inputAlwaysReceivedStackCount;
            if (owners == null || count < 0 || count > owners.Length)
                throw new InvalidOperationException("Cannot read the game's always-receiving input owners.");

            for (int i = 0; i < count; i++)
                if (owners[i]?.Owner?.Pointer == pointer)
                    return true;
            return false;
        }
    }
}
