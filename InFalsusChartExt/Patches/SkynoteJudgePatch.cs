using System.Reflection;
using HarmonyLib;

namespace InFalsusChartExt
{
    [HarmonyPatch]
    internal static class SkynoteJudgePatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => NativePatchTargetResolver.IsAvailable("judgeOz");
        [HarmonyTargetMethod]
        private static MethodBase TargetMethod() => NativePatchTargetResolver.ResolveHarmony("judgeOz");
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix(IfceRef0010.IfceRef0026 __instance) => SkynoteRuntime.AfterNativeJudge(__instance);
    }
}
