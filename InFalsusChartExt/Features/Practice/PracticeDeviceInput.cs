using UnityEngine;
using UnityEngine.InputSystem;

namespace InFalsusChartExt
{
    /// <summary>Reads configured desktop controls directly for one isolated practice visit.</summary>
    internal sealed class PracticeDeviceInput
    {
        private readonly Key[] _lanes;

        private PracticeDeviceInput(Key[] lanes) => _lanes = lanes;

        internal static PracticeDeviceInput TryCreate()
        {
            var configured = IfceRef0010.IfceRef0268.IfceRef0172;
            if (configured == null || configured.Length < PracticeGroundTap.LaneCount)
                return null;
            var keys = new Key[PracticeGroundTap.LaneCount];
            for (int i = 0; i < keys.Length; i++)
                keys[i] = configured[i];
            return new PracticeDeviceInput(keys);
        }

        internal (uint Pressed, uint Held, uint Released) ReadLanes()
        {
            var keyboard = Keyboard.current;
            uint pressed = 0, held = 0, released = 0;
            if (keyboard == null)
                return (pressed, held, released);
            for (int i = 0; i < _lanes.Length; i++)
            {
                Key key = _lanes[i];
                if (key == Key.None)
                    continue;
                var button = keyboard[key];
                if (button.wasPressedThisFrame)
                    pressed |= 1u << i;
                if (button.isPressed)
                    held |= 1u << i;
                if (button.wasReleasedThisFrame)
                    released |= 1u << i;
            }
            return (pressed, held, released);
        }

        internal static bool PausePressed => Application.isFocused &&
            Keyboard.current?.escapeKey.wasPressedThisFrame == true;

        internal readonly record struct Pointer(bool Present, int Device, int Contact, float Position, bool Action);

        internal static Pointer ReadPointer(Rect field)
        {
            if (!(field.width > 0) || !Application.isFocused)
                return default;

            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                float x = Normalize(touch.primaryTouch.position.ReadValue().x, field);
                return new Pointer(true, touch.deviceId, touch.primaryTouch.touchId.ReadValue(), x,
                    touch.primaryTouch.press.wasPressedThisFrame);
            }

            var mouse = Mouse.current;
            if (mouse == null)
                return default;
            bool action = mouse.leftButton.wasPressedThisFrame || mouse.scroll.ReadValue().y != 0f;
            return new Pointer(true, mouse.deviceId, 0, Normalize(mouse.position.ReadValue().x, field), action);
        }

        private static float Normalize(float x, Rect field) => Mathf.Clamp01((x - field.x) / field.width);
    }
}
