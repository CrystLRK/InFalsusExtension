using System;
using System.Reflection;
using HarmonyLib;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Install;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using IfceRef0004;
using IfceRef0006;
#elif BEPINEX
using IfceRef0005;
using IfceRef0007;
#endif

namespace InFalsusChartExt.CustomSong.Chart
{
    // Custom Span/template substitution retired. Validated requests enter only
    // through the four explicitly gated native launch boundaries.

    [HarmonyPatch]
    internal static class CustomSongCacheBoundaryPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() =>
            NativePatchTargetResolver.IsAvailable("songCache");

        [HarmonyTargetMethod]
        private static MethodBase TargetMethod() =>
            NativePatchTargetResolver.ResolveHarmony("songCache");

        [HarmonyPrefix]
        private static void Prefix()
        {
            if (BuildProfile.Supports(
                    NativeCapability.CustomSong) &&
                !CustomSongRuntime.IsInstalled)
            {
                SongLibraryInstaller.Tick();
            }
        }
    }

    [HarmonyPatch]
    internal static class CustomPackScenePatch
    {
        [HarmonyPrepare]
        private static bool Prepare() =>
            NativePatchTargetResolver.IsAvailable(
                "packSceneAwake");

        [HarmonyTargetMethod]
        private static MethodBase TargetMethod() =>
            NativePatchTargetResolver.ResolveHarmony(
                "packSceneAwake");

        [HarmonyPrefix]
        private static void Prefix(
            Il2Cppifapp.Game.PackSelectScene __instance)
        {
            if (!BuildProfile.Supports(
                    NativeCapability.CustomSong))
            {
                return;
            }
            SongLibraryInstaller.Tick();
            CustomSongRuntime.OnPackSceneAwake(
                __instance?.packSelectSceneAssets);
        }
    }

    [HarmonyPatch]
    internal static class CustomSongStringMappingPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() =>
            NativePatchTargetResolver.IsAvailable(
                "dynamicStringsAfter");

        [HarmonyTargetMethod]
        private static MethodBase TargetMethod() =>
            NativePatchTargetResolver.ResolveHarmony(
                "dynamicStringsAfter");

        [HarmonyPostfix]
        private static void Postfix(
            Il2Cppifapp.Game.Data.DynamicStringMapping __instance)
        {
            if (BuildProfile.Supports(
                    NativeCapability.CustomSong))
            {
                CustomSongRuntime.OnDynamicStringsDeserialized(
                    __instance);
            }
        }
    }
}
