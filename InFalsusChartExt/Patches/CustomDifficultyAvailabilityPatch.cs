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

#if LAYER_CANVAS
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void ListDelegate(IntPtr instance, IntPtr destination, IntPtr method);
        private static NativeDetourHook<ListDelegate> _listHook;
        private static ListDelegate _listOriginal, _listEntry, _listReplacement;
        private static NativeDetourHook<ListDelegate> _packHook;
        private static ListDelegate _packOriginal, _packEntry, _packReplacement;
        private static int _accessOffset;
        [ThreadStatic] private static IntPtr _listAccess;

        private static void BuildVisibleList(IntPtr instance, IntPtr destination, IntPtr method)
            => BuildList(false, instance, destination, method);

        private static void BuildPackList(IntPtr instance, IntPtr destination, IntPtr method)
            => BuildList(true, instance, destination, method);

        private static void BuildList(bool pack, IntPtr instance, IntPtr destination, IntPtr method)
        {
            lock (Gate)
            {
                var original = pack ? _packOriginal : _listOriginal;
                if ((pack ? _packHook : _listHook) == null)
                {
                    (pack ? _packEntry : _listEntry)(instance, destination, method);
                    return;
                }
                IntPtr previous = _listAccess;
                try
                {
                    _listAccess = instance == IntPtr.Zero || destination == IntPtr.Zero
                        ? IntPtr.Zero : Marshal.ReadIntPtr(instance, _accessOffset);
                    original(instance, destination, method);
                }
                finally { _listAccess = previous; }
            }
        }

        private static void InstallListScope()
        {
            IntPtr entry = NativePatchTargetResolver.ResolveNative("visibleSongList");
            _accessOffset = NativeAbiProfileStore.Selected.Int("Availability", "listAccessOffset");
            if (entry == IntPtr.Zero || _accessOffset != 4 * IntPtr.Size)
                throw new InvalidOperationException("Visible song list contract unavailable");
            _listEntry = Marshal.GetDelegateForFunctionPointer<ListDelegate>(entry);
            _listReplacement = BuildVisibleList;
            _listHook = new NativeDetourHook<ListDelegate> { Target = entry, DetourDelegate = _listReplacement };
            _listHook.Attach();
            _listOriginal = _listHook.Trampoline;
            if (!_listHook.IsHooked || _listOriginal == null)
                throw new InvalidOperationException("Visible song list dispatch failed");
            ChartExtMod.Log.Msg("[CustomSong] verified chart list scope installed");
            try
            {
                var pack = NativePatchTargetResolver.ResolveNative("packSongList");
                if (pack == IntPtr.Zero || pack == entry)
                    throw new InvalidOperationException("Pack song list contract unavailable");
                _packEntry = Marshal.GetDelegateForFunctionPointer<ListDelegate>(pack);
                _packReplacement = BuildPackList;
                _packHook = new NativeDetourHook<ListDelegate> { Target = pack, DetourDelegate = _packReplacement };
                _packHook.Attach();
                _packOriginal = _packHook.Trampoline;
                if (!_packHook.IsHooked || _packOriginal == null)
                    throw new InvalidOperationException("Pack song list dispatch failed");
                ChartExtMod.Log.Msg("[CustomSong] verified pack song list scope installed");
            }
            catch (Exception error)
            {
                _packHook?.Detach();
                _packHook = null;
                _packOriginal = null;
                ChartExtMod.Log.Error("[CustomSong] pack song list unavailable: " + error);
            }
        }
#endif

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
#if LAYER_CANVAS
                try { InstallListScope(); }
                catch (Exception e)
                {
                    _listHook?.Detach();
                    _listHook = null;
                    ChartExtMod.Log.Error("[CustomSong] visible song list unavailable: " + e);
                }
#endif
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
#if LAYER_CANVAS
                // The list probes Minimal even for songs with only higher charts.
                // Selection can use the very same flags, but outside this scope.
                bool forList = access != IntPtr.Zero && access == _listAccess && flags == byte.MaxValue &&
                    difficulty == (byte)Il2Cppifapp.Game.Data.ChartDifficultyFlag.Minimal;
                if (CustomDifficultyUnlockPatch.TryResolveChart(song, difficulty, forList, out byte resolved))
                    return resolved == 0 ? (byte)0 : _owned(owner, access, song, resolved, flags, method);
#else
                if (CustomDifficultyUnlockPatch.TryGetOwnedDifficulty(song, difficulty, out bool available))
                    return available ? _owned(owner, access, song, difficulty, flags, method) : (byte)0;
#endif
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
#if LAYER_CANVAS
                _packHook?.Detach(); _packHook = null;
                _packOriginal = null;
                _listHook?.Detach(); _listHook = null;
                _listOriginal = null;
#endif
                _hook?.Detach(); _hook = null;
                _original = null; _owned = null;
                _clone?.Dispose(); _clone = null;
                // Keep the one static callback and restored entry rooted for
                // native callbacks that were dispatched before detach.
            }
        }
    }
}
