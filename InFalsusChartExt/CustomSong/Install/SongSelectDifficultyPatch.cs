using System.Reflection;
using HarmonyLib;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Data;
using ifapp.Game.Scenes;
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
                    "_MN") is not null;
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
                "_MN");

        [HarmonyPrefix]
        private static void Prefix(
            SongId __0,
            ChartDifficultyFlag __1)
        {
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
            if (__result)
                SongSelectDifficultyAppearance.Refresh(__instance, __0.Value);
        }
    }
}
