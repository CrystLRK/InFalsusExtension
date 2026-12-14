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

        private readonly record struct Measurement(ReplayNativeGroundReceipt.Probe Receipt,
            ReplayFrameMetrics.Scope Judge);

        [HarmonyPrefix]
        private static void Prefix(Il2Cpp_E._VD __instance, double __0, out Measurement __state)
        {
            if (ReplayNativeWatch.OwnsJudge(__instance))
            {
                __state = default;
                return;
            }
            AutoplayRuntime.ApplyInputs(true, __0);
            var receipt = ReplayNativeGroundReceipt.BeforeJudge(__instance, __0);
            __state = new Measurement(receipt, ReplayFrameMetrics.Measure(ReplayStage.Judge));
        }

        [HarmonyPostfix]
        private static void Postfix(Il2Cpp_E._VD __instance, Measurement __state)
        {
            __state.Judge.Dispose();
            if (ReplayNativeWatch.OwnsJudge(__instance))
                return;
            ReplayNativeGroundReceipt.AfterJudge(__instance, __state.Receipt);
            AutoplayRuntime.ApplyOutcomes();
        }
    }
}
