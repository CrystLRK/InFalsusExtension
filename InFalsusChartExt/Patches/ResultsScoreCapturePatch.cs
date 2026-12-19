using System;
using HarmonyLib;
using InFalsusChartExt.CustomSong.Scores;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>
    /// Observes the final native result after ResultsScene.Start has updated
    /// the original high-score table. Only custom songs are persisted.
    /// </summary>
    [HarmonyPatch]
    internal static class ResultsScoreCapturePatch
    {
        [HarmonyPrepare]
        private static bool Prepare()
            => BuildProfile.Supports(NativeCapability.CustomScores);

        [HarmonyTargetMethod]
        private static System.Reflection.MethodBase TargetMethod()
            => NativePatchTargetResolver.ResolveHarmony("resultsStart");

        [HarmonyPriority(Priority.First)]
        [HarmonyPrefix]
        private static bool Prefix(ResultsScene __instance, out ReplayNativeResults __state)
            => ReplayNativeResults.BeforeStart(__instance, out __state);

        [HarmonyPostfix]
        private static void Postfix(ResultsScene __instance, ReplayNativeResults __state)
        {
            if (__state != null)
            {
                CustomRatingRun.Cancel();
                __state.AfterStart(__instance);
                return;
            }
            CustomRatingRun.Finish();
            CustomScoreRuntime.CaptureFinalResult();
            ReplayNativeWatch.OnOriginalResultsReady(__instance);
        }

        [HarmonyFinalizer]
        private static Exception Finalizer(Exception __exception, ReplayNativeResults __state)
            => __state == null ? __exception : __state.EndStart(__exception);
    }
}
