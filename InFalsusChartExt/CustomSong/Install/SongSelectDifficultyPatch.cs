using System.Reflection;
using HarmonyLib;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.SongSelect;
#elif BEPINEX
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.SongSelect;
#endif

namespace InFalsusChartExt.CustomSong.Install
{
    /// <summary>
    /// Updates selection and preview before native work, then gives the
    /// installed chart's display data to the successfully bound song view.
    /// </summary>
    [HarmonyPatch]
    internal static class SongSelectDifficultyPatch
    {
        private static bool _warned;

        [HarmonyPrepare]
        private static bool Prepare()
        {
            if (!BuildProfile.Supports(
                    NativeCapability.CustomSong))
                return false;
            bool available =
                AccessTools.Method(
                    typeof(SongSelectScene),
                    "IfceLookup0071") is not null;
            if (!available && !_warned)
            {
                _warned = true;
                ChartExtMod.Log.Warning(
                    "[CustomSong] song-select difficulty hooks were not " +
                    "found; per-difficulty preview/audio will use slot 0.");
            }
            return available;
        }

        [HarmonyTargetMethod]
        private static MethodBase TargetMethod() =>
            AccessTools.Method(
                typeof(SongSelectScene),
                "IfceLookup0071");

        [HarmonyPrefix]
        private static void Prefix(
            SongSelectScene __instance,
            SongId __0,
            ChartDifficultyFlag __1)
        {
            SongSelectDifficultyAppearance.BeforeSelection(__instance);
            SongSelectionState.Set(__0.Value, __1);
            if (!CustomSongRuntime.IsInstalled)
                return;
            SongLibraryInstaller.UpdatePreviewForSelection(
                __0.Value,
                SongSelectionState.DifficultySlot);
        }

        [HarmonyPostfix]
        private static void Postfix(SongSelectScene __instance, SongId __0, bool __result)
        {
            if (__instance != null)
                SongSelectDifficultyAppearance.Refresh(__instance, __result ? __0.Value : __instance.IfceRef0056.Value);
        }
    }

    [HarmonyPatch(typeof(MainActionButton), "IfceLookup0072")]
    internal static class SongSelectPlayDifficultyPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => BuildProfile.Supports(NativeCapability.CustomSong);

        [HarmonyPrefix]
        private static void Prefix(MainActionButton __instance) =>
            SongSelectDifficultyAppearance.BeforePlayRebind(__instance);

        [HarmonyPostfix]
        private static void Postfix(MainActionButton __instance, ChartDifficultyFlag __0) =>
            SongSelectDifficultyAppearance.AfterPlayRebind(__instance, __0);
    }

    [HarmonyPatch(typeof(SmallSongCard), "IfceLookup0073")]
    internal static class SmallSongCardDifficultyPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => BuildProfile.Supports(NativeCapability.CustomSong);

        [HarmonyPrefix]
        private static void Prefix(SmallSongCard __instance) =>
            SongSelectDifficultyAppearance.BeforeSmallCard(__instance);

        [HarmonyPostfix]
        private static void Postfix(SmallSongCard __instance) =>
            SongSelectDifficultyAppearance.AfterSmallCard(__instance);
    }
}
