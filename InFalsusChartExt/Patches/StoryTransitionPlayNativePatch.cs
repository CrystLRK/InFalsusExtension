using System;
using System.Runtime.InteropServices;

namespace InFalsusChartExt
{
    /// <summary>
    /// Routes only eligible ordinary starts to the original story challenge.
    /// All other starts call the native song-select body exactly once.
    /// </summary>
    internal static class StoryTransitionPlayNativePatch
    {
        private static NativeDetourHook<PlayDelegate> _detour;
        private static PlayDelegate _original;
        private static PlayDelegate _replacement;
        private static int _diagnostics;
        private static int _errors;
        internal static bool IsInstalled => _detour?.IsHooked == true;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void PlayDelegate(
            IntPtr instance,
            IntPtr methodInfo);

        internal static void Install()
        {
            if (_detour is not null ||
                (!BuildProfile.Supports(NativeCapability.SceneControl) && !BuildProfile.Supports(NativeCapability.CustomSong)))
                return;
            try
            {
                // Older profiles describe the return-button closure and have
                // a different ABI. Never install the new delegate on them.
                if (NativeAbiProfileStore.Selected is null ||
                    !NativeAbiProfileStore.Selected.PatchTargets.TryGetValue(
                        "songSelectStoryPlay", out var profile) ||
                    profile.GenericArity != 0 || profile.ReturnType != "System.Void" ||
                    profile.Class != nameof(Il2Cppifapp.Game.Scenes.SongSelectScene) ||
                    string.IsNullOrEmpty(profile.Method) ||
                    profile.ParameterTypes.Length != 0)
                {
                    ChartExtMod.Log.Msg(
                        "[ChartExt] story replay entry unavailable for this profile");
                    return;
                }
                IntPtr target =
                    NativePatchTargetResolver.ResolveNative(
                        "songSelectStoryPlay");
                if (target == IntPtr.Zero)
                    throw new MissingMethodException(
                        "songSelectStoryPlay native entry was not resolved: " +
                        NativePatchTargetResolver.DescribeNativeFailure(
                            "songSelectStoryPlay"));
                ChartExtMod.Log.Msg(
                    "[ChartExt] story transition play native target: " +
                    $"0x{target.ToInt64():X}");
                _replacement = Detour;
                _detour = new NativeDetourHook<PlayDelegate>();
                _detour.Target = target;
                _detour.DetourDelegate = _replacement;
                _detour.Attach();
                if (!_detour.IsHooked)
                    throw new InvalidOperationException(
                        "songSelectStoryPlay native detour failed");
                _original = _detour.Trampoline;
                ChartExtMod.Log.Msg(
                    "[ChartExt] story transition play native detour installed");
            }
            catch (Exception exception)
            {
                LogError("install", exception);
                Uninstall();
            }
        }

        internal static void Uninstall()
        {
            try { _detour?.Detach(); }
            catch { }
            _detour = null;
            _original = null;
            _replacement = null;
        }

        private static void Detour(
            IntPtr instance,
            IntPtr methodInfo)
        {
            try
            {
                if (instance != IntPtr.Zero)
                {
                    if (PracticeRuntime.TryOpenDefault(instance)) return;
                    if(CustomSongLaunchRoutes.TrySongSelect(instance)) return;
                    if (StoryTransitionLaunchRuntime.StoryReplayMode &&
                        _diagnostics++ < 8)
                    {
                        try
                        {
                            ChartExtMod.Log.Msg(
                                "[ChartExt] story replay native play callback " +
                                "entry=SongSelectScene.IfceLookup0155 enabled=true");
                        }
                        catch { }
                    }
                    if (StoryTransitionLaunchRuntime
                        .TryStartReplayFromNativeScene(instance))
                        return;
                }
            }
            catch (Exception exception)
            {
                LogError("detour", exception);
            }
            _original(instance, methodInfo);
        }

        private static void LogError(string stage, Exception error)
        {
            if (_errors++ >= 5)
                return;
            try
            {
                ChartExtMod.Log.Warning(
                    $"[ChartExt] story transition native {stage} failed: " +
                    error.Message);
            }
            catch
            {
            }
        }
    }
}
