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
    internal sealed class PracticeInputReceiver : InputReceiver
    {
        public PracticeInputReceiver(IntPtr pointer) : base(pointer) { }

        public bool IfceRef0243() => true;

        public override bool IfceRef0244(Key key, double seconds, ref CurrentKeyboardModifiersState modifiers)
        {
            return PracticeNativeInput.For(this)?.ReadKey(key, true, seconds, ref modifiers) == true;
        }

        public override void IfceRef0245(Key key, double seconds, ref CurrentKeyboardModifiersState modifiers)
        {
            PracticeNativeInput.For(this)?.ReadKey(key, false, seconds, ref modifiers);
        }

        public override void IfceRef0286(Vector2 position, Vector2 auxiliary, Vector2 delta, double seconds, ref Ray ray)
        {
            PracticeNativeInput.For(this)?.ReadPointer(position, auxiliary, delta, seconds, ref ray);
        }
    }

    /// <summary>Registers one receiver for the disabled GameScene's practice driver.</summary>
    internal sealed class PracticeNativeInput : IDisposable
    {
        internal delegate bool ReadClock(out double chartMs, out double rate);

        private static PracticeNativeInput _current;
        private static bool _registered;
        private readonly GameScene _scene;
        private readonly InputManager _input;
        private readonly GameObject _root;
        private readonly PracticeNativeFrame _frame;
        private readonly ReadClock _clock;
        private readonly Action<Exception> _failure;
        private PracticeInputReceiver _receiver;
        private bool _claimed;
        private bool _open;

        private PracticeNativeInput(GameScene scene, PracticeNativeFrame frame, ReadClock clock, Action<Exception> failure)
        {
            _scene = scene;
            _input = InputManager.Instance;
            _frame = frame;
            _clock = clock;
            _failure = failure;
            _root = new GameObject("IFCE practice input");
        }

        internal static PracticeNativeInput Take(GameScene scene, PracticeNativeFrame frame, ReadClock clock,
            Action<Exception> failure)
        {
            if (_current != null || scene == null || scene.enabled || GameScene.IfceRef0034?.Pointer != scene.Pointer ||
                !ReplayNativeGroundReceipt.SupportsCurrentProfile() || InputManager.Instance == null)
                throw new InvalidOperationException("Practice does not own the native gameplay input.");
            if (!_registered)
            {
#if MELONLOADER
                MelonInputRegistration.Register<PracticeInputReceiver>();
#else
                ClassInjector.RegisterTypeInIl2Cpp<PracticeInputReceiver>();
#endif
                _registered = true;
            }

            var lease = new PracticeNativeInput(scene, frame, clock, failure);
            try
            {
                lease._root.transform.SetParent(scene.transform, false);
                lease._receiver = lease._root.AddComponent<PracticeInputReceiver>();
                if (lease._receiver == null || !HasExpectedDispatch(lease._receiver))
                    throw new InvalidOperationException("Practice input virtual dispatch is unavailable.");
                lease._input.TakeInputControl(lease._receiver);
                lease._claimed = true;
                if (!lease.ContainsReceiver() || EngineMouseInputLease.ContainsAlwaysReceiver(lease._input, scene.Pointer))
                    throw new InvalidOperationException("The original input receiver was not released.");
                _current = lease;
                return lease;
            }
            catch
            {
                lease.Dispose();
                throw;
            }
        }

        internal void Allow(bool open)
        {
            if (_open == open)
                return;
            _open = open;
            if (!open)
                _frame.ReleaseControls();
        }

        internal static PracticeNativeInput For(PracticeInputReceiver sender)
        {
            var owner = _current;
            return owner?._open == true && owner._receiver != null && sender.Pointer == owner._receiver.Pointer &&
                Application.isFocused && owner._scene != null && !owner._scene.enabled &&
                GameScene.IfceRef0034?.Pointer == owner._scene.Pointer && InputManager.Instance?.Pointer == owner._input.Pointer &&
                owner._input.IsAllInputEnabled() ? owner : null;
        }

        internal bool ReadKey(Key key, bool down, double seconds, ref CurrentKeyboardModifiersState modifiers)
        {
            try
            {
                if (PracticeRuntime.PracticeAutoplayActive && !AutoplayRuntime.SkyOnly ||
                    !_clock(out double chartMs, out double rate))
                    return false;
                return _frame.ReadGround(key, down, seconds, ref modifiers, chartMs, rate);
            }
            catch (Exception error) { Fail(error); return false; }
        }

        internal void ReadPointer(Vector2 position, Vector2 auxiliary, Vector2 delta, double seconds, ref Ray ray)
        {
            try
            {
                if ((!PracticeRuntime.PracticeAutoplayActive || AutoplayRuntime.GroundOnly) &&
                    _clock(out double chartMs, out double rate))
                    _frame.ReadPointer(position, auxiliary, delta, seconds, ref ray, chartMs, rate);
            }
            catch (Exception error) { Fail(error); }
        }

        private void Fail(Exception error)
        {
            _open = false;
            _failure(error);
        }

        private bool ContainsReceiver() =>
            EngineMouseInputLease.ContainsAlwaysReceiver(_input, _receiver.Pointer);

        private static bool HasExpectedDispatch(PracticeInputReceiver receiver)
        {
            IntPtr baseType = Il2CppClassPointerStore<InputReceiver>.NativeClassPtr;
            IntPtr actualType = IL2CPP.il2cpp_object_get_class(receiver.Pointer);
            return baseType != IntPtr.Zero && actualType != IntPtr.Zero && actualType != baseType &&
                Overrides("IfceLookup0111", 0) && Overrides("IfceLookup0112", 3) && Overrides("IfceLookup0113", 3) && Overrides("IfceLookup0114", 5);

            bool Overrides(string name, int count)
            {
                IntPtr original = IL2CPP.il2cpp_class_get_method_from_name(baseType, name, count);
                IntPtr ours = IL2CPP.il2cpp_class_get_method_from_name(actualType, name, count);
                return original != IntPtr.Zero && ours != IntPtr.Zero && ours != original &&
                    IL2CPP.il2cpp_object_get_virtual_method(receiver.Pointer, original) == ours;
            }
        }

        public void Dispose()
        {
            if (ReferenceEquals(_current, this))
                _current = null;
            _open = false;
            try
            {
                if (_claimed && _input != null && InputManager.Instance?.Pointer == _input.Pointer && _receiver != null)
                    _input.ReleaseInputControl(_receiver);
            }
            finally
            {
                _claimed = false;
                _receiver = null;
                if (_root != null)
                {
                    _root.SetActive(false);
                    UnityEngine.Object.Destroy(_root);
                }
            }
        }
    }
}
