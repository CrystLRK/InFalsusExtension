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
            var configured = Il2Cpp_E._YD._JfA;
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
    }
}
