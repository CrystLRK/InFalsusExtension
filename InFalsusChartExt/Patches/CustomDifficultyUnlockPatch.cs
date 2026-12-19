using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
#elif BEPINEX
using ifapp.Game.Data;
#endif
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;

namespace InFalsusChartExt
{
    /// <summary>
    /// Replaces only the profile-validated native _NH._uoA entry. Harmony
    /// cannot safely marshal its by-ref SongInfo argument on IL2CPP.
    /// </summary>
    internal static class CustomDifficultyUnlockPatch
    {
        private const int SongInfoBaseNameOffset = 8;
        private static NativeDetourHook<DifficultyStatusDelegate>
            _detour;
        private static DifficultyStatusDelegate _original;
        private static DifficultyStatusDelegate _replacement;
        private static int _errors;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate byte DifficultyStatusDelegate(
            IntPtr instance,
            IntPtr dataAccess,
            IntPtr songInfo,
            byte difficulty,
            byte flags,
            IntPtr methodInfo);

        internal static void Install()
        {
            if (!BuildProfile.Supports(
                    NativeCapability.CustomDifficultyUnlock) ||
                _detour is not null)
                return;
            try
            {
                IntPtr target =
                    NativePatchTargetResolver.ResolveNative(
                        "difficultyStatus");
                if (target == IntPtr.Zero)
                    throw new MissingMethodException(
                        "difficultyStatus native entry was not resolved");
                _replacement = Detour;
                _detour = new NativeDetourHook<
                    DifficultyStatusDelegate>();
                _detour.Target = target;
                _detour.DetourDelegate = _replacement;
                _detour.Attach();
                if (!_detour.IsHooked)
                    throw new InvalidOperationException(
                        "difficultyStatus native detour failed");
                _original = _detour.Trampoline;
                ChartExtMod.Log.Msg(
                    "[ChartExt] difficulty unlock native detour installed");
                CustomDifficultyAvailabilityPatch.Install();
            }
            catch (Exception exception)
            {
                LogError("install", exception);
                Uninstall();
            }
        }

        internal static void Uninstall()
        {
            CustomDifficultyAvailabilityPatch.Uninstall();
            try { _detour?.Detach(); }
            catch { }
            _detour = null;
            _original = null;
            _replacement = null;
        }

        private static byte Detour(
            IntPtr instance,
            IntPtr dataAccess,
            IntPtr songInfo,
            byte difficulty,
            byte flags,
            IntPtr methodInfo)
        {
            byte original = _original(
                instance,
                dataAccess,
                songInfo,
                difficulty,
                flags,
                methodInfo);
            if (original == 0 || songInfo == IntPtr.Zero)
                return original;
            try
            {
                return TryGetOwnedDifficulty(songInfo, difficulty, out bool available) && available
                    ? (byte)IfceRef0012.IfceRef0384.IfceRef0385
                    : original;
            }
            catch (Exception exception)
            {
                LogError("detour", exception);
                return original;
            }
        }

        internal static bool TryGetOwnedDifficulty(IntPtr songInfo, byte difficulty, out bool available)
        {
            bool owned = TryResolveChart(songInfo, difficulty, false, out byte resolved);
            available = resolved != 0;
            return owned;
        }

        internal static bool TryResolveChart(IntPtr songInfo, byte difficulty, bool forList, out byte resolved)
        {
            resolved = 0;
            if (songInfo == IntPtr.Zero || CustomSongRuntime.ValidatedGeneration == 0 ||
                !CustomSongRuntime.TryGetSongByRuntimeId((ushort)Marshal.ReadInt16(songInfo), out var song)) return false;
            IntPtr basePointer = Marshal.ReadIntPtr(songInfo + SongInfoBaseNameOffset);
            if (basePointer == IntPtr.Zero || !string.Equals(IL2CPP.Il2CppStringToManaged(basePointer),
                song.BaseName, StringComparison.Ordinal)) return false;
            for (int i = 0; i < song.Charts.Count; i++)
            {
                var chart = song.Charts[i];
                byte candidate = (byte)chart.Difficulty;
                if ((!forList && candidate != difficulty) ||
                    !CustomSongRuntime.TryGetValidatedChart(chart, out _)) continue;
                resolved = candidate;
                break;
            }
            return true;
        }

        private static void LogError(
            string stage,
            Exception exception)
        {
            if (_errors++ >= 5)
                return;
            try
            {
                ChartExtMod.Log.Error(
                    $"[ChartExt] difficulty unlock {stage} failed: " +
                    exception);
            }
            catch
            {
            }
        }
    }
}
