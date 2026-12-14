using System.Reflection;
using HarmonyLib;

namespace InFalsusChartExt
{
    [HarmonyPatch]
    internal static class AutoplayOutcomePatch
    {
        [HarmonyPrepare]
        private static bool Prepare() =>
            NativePatchTargetResolver.IsAvailable("judgeOz");

        [HarmonyTargetMethod]
        private static MethodBase TargetMethod() =>
            NativePatchTargetResolver.ResolveHarmony("judgeOz");

        [HarmonyPrefix]
        private static void Prefix(IfceRef0010.IfceRef0026 __instance, double __0, out ReplayNativeGroundReceipt.Probe __state)
        {
            if (ReplayNativeWatch.OwnsJudge(__instance))
            {
                __state = default;
                return;
            }
            AutoplayRuntime.ApplyInputs(true, __0);
            CustomRatingRun.BeforeJudge(__instance);
            __state = ReplayNativeGroundReceipt.BeforeJudge(__instance, __0);
        }

        [HarmonyPostfix]
        private static void Postfix(IfceRef0010.IfceRef0026 __instance, ReplayNativeGroundReceipt.Probe __state)
        {
            OutsideGround.AfterNativeJudge(__instance);
            if (ReplayNativeWatch.OwnsJudge(__instance))
                return;
            ReplayNativeGroundReceipt.AfterJudge(__instance, __state);
            AutoplayRuntime.ApplyOutcomes();
        }
    }
}
