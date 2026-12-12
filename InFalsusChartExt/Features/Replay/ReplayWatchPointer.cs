using System;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace InFalsusChartExt
{
    /// <summary>Collects replay controls across all InputSystem updates in one game frame.</summary>
    internal sealed class ReplayWatchPointer : IDisposable
    {
        internal enum Control { None, Exit, Expand, Timeline, RangeStart, RangeEnd, Play, StepBack, StepForward, StepMenu, TargetMenu, Step1, Step10, Step100, Step1000, PickA, PickHead, PickB, PracticeLoop, PracticeMirror, Settings, Outside, Speed, SpeedOutside, SpeedText,
            Slower, Faster, ApplySpeed, MenuBackground, Range, RangeName, SaveRange,
            PreviousRange, NextRange, ReadRange, ResetRange, NormalPlay, PracticeAutoplay, PracticeScroll, ContinueOriginal }

        internal readonly record struct Frame(
            Control Click, Vector2? TimelinePosition, Control DragControl, bool DragInProgress,
            bool TogglePlayback, bool CancelEdit, bool CommitEdit);

        private readonly Func<Vector2, Control> _hit;
        private readonly Func<Control, Vector2, float> _grabOffset;
        private float _offset;
        private readonly Il2CppSystem.Action<InputEventPtr, InputDevice> _listener;
        private bool _available, _registered;
        private int? _device;
        private int _lastEdgeFrame = -1;
        private Control _captured, _click, _dragControl;
        private Vector2? _timelinePosition;
        private bool _togglePlayback, _cancelEdit, _commitEdit;
        private Exception _failure;

        internal ReplayWatchPointer(Func<Vector2, Control> hit, Func<Control, Vector2, float> grabOffset = null)
        {
            _hit = hit;
            _grabOffset = grabOffset;
            _listener = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<InputEventPtr, InputDevice>>(
                new Action<InputEventPtr, InputDevice>(OnEvent));
            InputSystem.onEvent += _listener;
            _registered = true;
        }

        internal bool InFlight => _device.HasValue || _lastEdgeFrame == Time.frameCount;

        internal void SetAvailable(bool available)
        {
            _available = available;
            if (!available)
                Cancel();
        }

        internal Frame Read()
        {
            if (_failure != null)
                throw new InvalidOperationException("The replay control pointer listener failed.", _failure);
            if (!Application.isFocused ||
                (_device is int id && InputSystem.GetDeviceById(id) == null))
                Cancel();
            var frame = new Frame(_click, _timelinePosition, _dragControl,
                IsDrag(_captured) || _dragControl != Control.None,
                _togglePlayback, _cancelEdit, _commitEdit);
            ClearFrame();
            return frame;
        }

        private void OnEvent(InputEventPtr inputEvent, InputDevice device)
        {
            if (!_available || !Application.isFocused || device == null || !inputEvent.valid ||
                (!inputEvent.IsA<StateEvent>() && !inputEvent.IsA<DeltaStateEvent>()))
                return;

            try
            {
                var mouse = device.TryCast<Mouse>();
                if (mouse == null)
                {
                    if (device.TryCast<Keyboard>() is { } keyboard)
                    {
                        _togglePlayback |= Pressed(keyboard.spaceKey, inputEvent);
                        _cancelEdit |= Pressed(keyboard.escapeKey, inputEvent);
                        _commitEdit |= Pressed(keyboard.enterKey, inputEvent) || Pressed(keyboard.numpadEnterKey, inputEvent);
                    }
                    return;
                }
                if (_device is int held && held != mouse.deviceId)
                    return;

                var button = mouse.leftButton;
                bool readButton = button.ReadValueFromEvent(inputEvent, out float value) && float.IsFinite(value);
                bool pressed = readButton && button.IsValueConsideredPressed(value);
                bool down = readButton && pressed && !button.isPressed;
                bool up = readButton && !pressed && button.isPressed;
                if (!down && !_device.HasValue)
                    return;

                bool hasPosition = mouse.position.ReadValueFromEvent(inputEvent, out Vector2 position);
                if (!hasPosition && (down || up))
                {
                    position = mouse.position.ReadValue();
                    hasPosition = true;
                }
                hasPosition &= float.IsFinite(position.x) && float.IsFinite(position.y);
                if (down)
                {
                    _device = mouse.deviceId;
                    _lastEdgeFrame = Time.frameCount;
                    _captured = hasPosition ? _hit(position) : Control.None;
                    _offset = IsDrag(_captured) ? _grabOffset?.Invoke(_captured, position) ?? 0f : 0f;
                }

                if (IsDrag(_captured) && hasPosition)
                {
                    _dragControl = _captured;
                    _timelinePosition = new Vector2(position.x - _offset, position.y);
                }
                if (!up)
                    return;

                _lastEdgeFrame = Time.frameCount;
                if (!IsDrag(_captured) && hasPosition &&
                    _captured != Control.None && _captured == _hit(position))
                    _click = _captured;
                _device = null;
                _captured = Control.None;
            }
            catch (Exception error)
            {
                _failure = error;
                SetAvailable(false);
            }
        }

        private static bool IsDrag(Control control) =>
            control is Control.Timeline or Control.RangeStart or Control.RangeEnd;

        private static bool Pressed(UnityEngine.InputSystem.Controls.KeyControl key, InputEventPtr inputEvent) =>
            key != null && key.ReadValueFromEvent(inputEvent, out float value) &&
            float.IsFinite(value) && key.IsValueConsideredPressed(value) && !key.isPressed;

        private void ClearFrame()
        {
            _click = _dragControl = Control.None;
            _timelinePosition = null;
            _togglePlayback = _cancelEdit = _commitEdit = false;
        }

        private void Cancel()
        {
            _device = null;
            _captured = Control.None;
            ClearFrame();
        }

        public void Dispose()
        {
            SetAvailable(false);
            if (!_registered)
                return;
            InputSystem.onEvent -= _listener;
            _registered = false;
        }
    }
}
