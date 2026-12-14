using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Input;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    internal sealed class ReplayPointerInputReceiver : InputReceiver
    {
        public ReplayPointerInputReceiver(IntPtr pointer) : base(pointer) { }

        // ClassInjector matches the native getter name, rather than the CLR property name.
        public bool IfceRef0243() => true;

        public override void IfceRef0286(Vector2 position, Vector2 auxiliary, Vector2 movement, double seconds, ref Ray ray)
            => ReplayPlayerCapture.ObservePointer(this, movement.x, seconds);
    }

    internal sealed class ReplayPointerObservation : IDisposable
    {
        private static bool _registered;
        private readonly InputManager _input;
        private readonly GameObject _root;
        private readonly ReplayPointerInputReceiver _receiver;
        private bool _disposed;

        private ReplayPointerObservation(InputManager input, GameObject root, ReplayPointerInputReceiver receiver)
        {
            _input = input;
            _root = root;
            _receiver = receiver;
        }

        private static ReplayPointerObservation Unavailable(string reason)
        {
            if (ReplayDiagnostics.Active is { } run) run.Admission = reason;
            return null;
        }

        internal static ReplayPointerObservation TryAttach(GameScene scene)
        {
            var input = InputManager.Instance;
            if (input == null || scene == null || IndexOf(input, scene.Pointer) < 0)
                return Unavailable("pointer-source");
            if (!_registered)
            {
#if MELONLOADER
                MelonInputRegistration.Register<ReplayPointerInputReceiver>();
#else
                ClassInjector.RegisterTypeInIl2Cpp<ReplayPointerInputReceiver>();
#endif
                _registered = true;
            }

            var root = new GameObject("IFCE replay pointer observer");
            ReplayPointerObservation observation = null;
            bool attached = false;
            try
            {
                root.transform.SetParent(scene.transform, false);
                var receiver = root.AddComponent<ReplayPointerInputReceiver>();
                if (receiver == null || !HasExpectedDispatch(receiver))
                    return Unavailable("pointer-dispatch");

                observation = new ReplayPointerObservation(input, root, receiver);
                input.TakeInputControl(receiver);
                int sourceIndex = IndexOf(input, scene.Pointer);
                int observerIndex = IndexOf(input, receiver.Pointer);
                if (sourceIndex < 0 || observerIndex <= sourceIndex)
                    return Unavailable("pointer-order");
                attached = true;
                return observation;
            }
            finally
            {
                if (!attached)
                {
                    if (observation != null)
                        observation.Dispose();
                    else
                        UnityEngine.Object.Destroy(root);
                }
            }
        }

        internal bool Matches(ReplayPointerInputReceiver receiver) => !_disposed && _receiver != null &&
            receiver != null && _receiver.Pointer == receiver.Pointer && _input != null &&
            InputManager.Instance?.Pointer == _input.Pointer;

        private static bool HasExpectedDispatch(ReplayPointerInputReceiver receiver)
        {
            var baseClass = Il2CppClassPointerStore<InputReceiver>.NativeClassPtr;
            var actualClass = IL2CPP.il2cpp_object_get_class(receiver.Pointer);
            if (baseClass == IntPtr.Zero || actualClass == IntPtr.Zero || baseClass == actualClass)
                return false;
            return UsesObserverMethod("IfceLookup0111", 0) && UsesObserverMethod("IfceLookup0114", 5);

            bool UsesObserverMethod(string name, int argumentCount)
            {
                var original = IL2CPP.il2cpp_class_get_method_from_name(baseClass, name, argumentCount);
                var replacement = IL2CPP.il2cpp_class_get_method_from_name(actualClass, name, argumentCount);
                return original != IntPtr.Zero && replacement != IntPtr.Zero && original != replacement &&
                    IL2CPP.il2cpp_object_get_virtual_method(receiver.Pointer, original) == replacement;
            }
        }

        private static int IndexOf(InputManager input, IntPtr owner)
        {
            var entries = input.inputAlwaysReceivedStack;
            int count = input.inputAlwaysReceivedStackCount;
            if (entries == null || count < 0 || count > entries.Length)
                return -1;
            for (int i = 0; i < count; i++)
                if (entries[i]?.Owner?.Pointer == owner)
                    return i;
            return -1;
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            try
            {
                if (_input != null && InputManager.Instance?.Pointer == _input.Pointer)
                    _input.ReleaseInputControl(_receiver);
            }
            finally
            {
                if (_root != null)
                    UnityEngine.Object.Destroy(_root);
            }
        }
    }
}
