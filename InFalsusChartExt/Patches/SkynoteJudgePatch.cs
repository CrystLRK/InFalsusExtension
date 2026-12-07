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
        private static void Postfix(Il2Cpp_E._VD __instance) => SkynoteRuntime.AfterNativeJudge(__instance);
    }
}
