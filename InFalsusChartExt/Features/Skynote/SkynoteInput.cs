using UnityEngine;
using UnityEngine.InputSystem;

namespace InFalsusChartExt
{
    /// <summary>Read-only, once-per-frame edge broadcast. Never consumes native input.</summary>
    internal static class SkynoteInput
    {
        private static int _frame = -1;
        private static bool _armed;

        internal static bool Gate => Application.isFocused &&
            (byte)Il2Cpp_E._VD._a == 2 && !TimingGroupRuntime.IsPauseLayerActive();

        internal static void ObserveGate()
        {
            if (!Gate) Suppress();
        }

        internal static bool ReadAction()
        {
            int frame = Time.frameCount;
            if (!Gate) { Suppress(); return false; }
            if (!_armed) { _armed = true; _frame = frame; return false; }
            if (_frame == frame) return false;
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;
            float scroll = mouse.scroll.ReadValue().y;
            bool action = mouse.leftButton.wasPressedThisFrame || (float.IsFinite(scroll) && scroll != 0f);
            if (action) _frame = frame;
            return action;
        }

        internal static void Suppress() { _armed = false; _frame = Time.frameCount; }
    }
}
