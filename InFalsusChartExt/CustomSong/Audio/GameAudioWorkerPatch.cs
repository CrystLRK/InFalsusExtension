using System.Reflection;
using HarmonyLib;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
using IfceRef0002;
#elif BEPINEX
using ifapp.Game.Scenes;
using IfceRef0003;
#endif

namespace InFalsusChartExt.CustomSong.Audio
{
    /// <summary>
    /// `GameScene._bl(_Cg)` disposes the old audio worker and builds a new one
    /// from the controller's Sound. Install the custom Sound before that
    /// happens so the worker caches the custom track length instead of the
    /// template length.
    /// </summary>
    [HarmonyPatch]
    internal static class GameAudioWorkerPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() =>
            AccessTools.Method(
                typeof(GameScene), "IfceLookup0068") is not null;

        [HarmonyTargetMethod]
        private static MethodBase TargetMethod() =>
            AccessTools.Method(
                typeof(GameScene), "IfceLookup0068");

        [HarmonyPrefix]
        private static void Prefix(IfceRef0027 __0) =>
            CustomSongAudioController.PrepareBeforeAudioWorker(__0);
    }
}
