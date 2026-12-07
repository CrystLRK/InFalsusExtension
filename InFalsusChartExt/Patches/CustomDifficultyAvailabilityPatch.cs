using System;
using System.Runtime.InteropServices;
using InFalsusChartExt.CustomSong.Discovery;

namespace InFalsusChartExt
{
    internal static class CustomDifficultyAvailabilityPatch
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate byte AvailabilityDelegate(IntPtr owner, IntPtr access, IntPtr song, byte difficulty, byte flags, IntPtr method);
        private static NativeDetourHook<AvailabilityDelegate> _hook;
        private static AvailabilityDelegate _original, _owned, _replacement;
        private static OwnedDifficultyAvailabilityClone _clone;
        private static readonly object Gate = new();
        private static AvailabilityDelegate _entry;
        private static int _errors;

        internal static void Install()
        {
            lock (Gate) InstallLocked();
        }

        private static void InstallLocked()
        {
            if (_hook != null || !NativePatchTargetResolver.IsAvailable("difficultyAvailability")) return;
            try
            {
                IntPtr entry = NativePatchTargetResolver.ResolveNative("difficultyAvailability");
                if (entry == IntPtr.Zero) throw new InvalidOperationException("Custom availability native entry unavailable");
                _entry = Marshal.GetDelegateForFunctionPointer<AvailabilityDelegate>(entry);
                _clone = OwnedDifficultyAvailabilityClone.Create(entry);
                _owned = Marshal.GetDelegateForFunctionPointer<AvailabilityDelegate>(_clone.Entry);
                _replacement = Detour;
                _hook = new NativeDetourHook<AvailabilityDelegate> { Target = entry, DetourDelegate = _replacement };
                _hook.Attach(); _original = _hook.Trampoline;
                if (!_hook.IsHooked) throw new InvalidOperationException("Custom availability native dispatch failed");
                ChartExtMod.Log.Msg("[CustomSong] owned difficulty availability dispatch installed");
            }
            catch (Exception e) { Uninstall(); ChartExtMod.Log.Error("[CustomSong] owned difficulty availability install failed: " + e); }
        }

        private static byte Detour(IntPtr owner, IntPtr access, IntPtr song, byte difficulty, byte flags, IntPtr method)
        {
            lock (Gate) return Query(owner, access, song, difficulty, flags, method);
        }

        private static byte Query(IntPtr owner, IntPtr access, IntPtr song, byte difficulty, byte flags, IntPtr method)
        {
            // A callback already dispatched when shutdown began may enter after
            // detach. Use the restored native entry, never a released trampoline.
            if (_hook == null) return _entry(owner, access, song, difficulty, flags, method);
            try
            {
                if (CustomDifficultyUnlockPatch.TryGetOwnedDifficulty(song, difficulty, out bool available))
                    return available ? _owned(owner, access, song, difficulty, flags, method) : (byte)0;
            }
            catch (Exception e)
            {
                if (_errors++ < 3) ChartExtMod.Log.Error("[CustomSong] owned availability identity failed: " + e);
            }
            return _original(owner, access, song, difficulty, flags, method);
        }

        internal static void Uninstall()
        {
            lock (Gate)
            {
                _hook?.Detach(); _hook = null;
                _original = null; _owned = null;
                _clone?.Dispose(); _clone = null;
                // Keep the one static callback and restored entry rooted for
                // native callbacks that were dispatched before detach.
            }
        }
    }
}
