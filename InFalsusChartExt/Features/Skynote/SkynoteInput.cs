using System;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace InFalsusChartExt
{
    /// <summary>Read-only raw-event capture; extra input updates cannot erase an action.</summary>
    internal static class SkynoteInput
    {
        private static int _frame = -1;
        private static int _pendingFrame = -1;
        private static bool _armed;
        private static bool _active;
        private static bool _registered;
        private static bool _failed;
        private static int _errors;
        private static Il2CppSystem.Action<InputEventPtr, InputDevice> _handler;

        internal static bool GameplayGate =>
            (byte)IfceRef0010.IfceRef0026.IfceRef0001 == 2 && !TimingGroupRuntime.IsPauseLayerActive();
        internal static bool Gate => Application.isFocused && GameplayGate;
        private static bool AcceptDeviceAction =>
            Gate && !AutoplayRuntime.EngineOwnsSkyInput && !ReplayNativeWatch.OwnsActiveGame;

        internal static void ObserveGate()
        {
            if (!AcceptDeviceAction) Suppress();
        }

        internal static void Start()
        {
            Suppress();
            _handler ??= DelegateSupport.ConvertDelegate<
                Il2CppSystem.Action<InputEventPtr, InputDevice>>(
                new Action<InputEventPtr, InputDevice>(OnInputEvent));
            if (!_registered)
            {
                InputSystem.onEvent += _handler;
                _registered = true;
            }
            _failed = false;
            _active = true;
        }

        private static void OnInputEvent(InputEventPtr inputEvent, InputDevice device)
        {
            if (!_active || _failed) return;
            try
            {
                if (!AcceptDeviceAction) { Suppress(); return; }
                if (!_armed || !inputEvent.valid || device == null ||
                    (!inputEvent.IsA<StateEvent>() && !inputEvent.IsA<DeltaStateEvent>())) return;
                Mouse mouse = device.TryCast<Mouse>();
                if (mouse == null) return;
                // onEvent runs before this event is applied to the device. A
                // partial delta event must not invent a missing button release.
                var button = mouse.leftButton;
                bool clicked = button.ReadValueFromEvent(inputEvent, out float value) &&
                    float.IsFinite(value) && button.IsValueConsideredPressed(value) && !button.isPressed;
                bool scrolled = mouse.scroll.ReadValueFromEvent(inputEvent, out Vector2 scroll) &&
                    float.IsFinite(scroll.y) && scroll.y != 0f;
                if (clicked || scrolled) _pendingFrame = Time.frameCount;
            }
            catch (Exception error)
            {
                _failed = true;
                _pendingFrame = -1;
                if (_errors++ < 5) ChartExtMod.Log.Error("[ChartExt] Skynote input disabled: " + error);
            }
        }

        internal static bool ReadAction()
        {
            int frame = Time.frameCount;
            if (!_active || !AcceptDeviceAction) { Suppress(); return false; }
            if (!_armed) { _armed = true; _frame = frame; return false; }
            if (_frame == frame) return false;
            bool action = !_failed && _pendingFrame == frame;
            if (action) _frame = frame;
            return action;
        }

        internal static void Suppress()
        {
            _armed = false; _frame = Time.frameCount; _pendingFrame = -1;
        }

        internal static void Stop()
        {
            _active = false;
            Suppress();
            if (!_registered) return;
            try
            {
                InputSystem.onEvent -= _handler;
                _registered = false;
            }
            catch (Exception error)
            {
                // Keep the registration identity if removal failed. The inactive
                // callback is harmless, and a later Start cannot register twice.
                if (_errors++ < 5) ChartExtMod.Log.Error("[ChartExt] Skynote input cleanup failed: " + error);
            }
        }
    }
}
