using HarmonyLib;

namespace InFalsusChartExt
{
    [HarmonyPatch]
    internal static class AutoplayResultsCompletePatch
    {
        [HarmonyPrepare]
        private static bool Prepare()
            => BuildProfile.Supports(
                NativeCapability.AutoplayScoreGuard);

        [HarmonyTargetMethod]
        private static System.Reflection.MethodBase TargetMethod()
            => NativePatchTargetResolver.ResolveHarmony(
                "resultsStart");

        [HarmonyPriority(Priority.Last)]
        [HarmonyPostfix]
        private static void Postfix()
            => AutoplayScoreGuard.CompleteResultsStart();
    }

    [HarmonyPatch]
    internal static class AutoplaySaveFreezePatch
    {
        [HarmonyPrepare]
        private static bool Prepare()
            => BuildProfile.Supports(
                NativeCapability.AutoplayScoreGuard);

        [HarmonyTargetMethod]
        private static System.Reflection.MethodBase TargetMethod()
            => NativePatchTargetResolver.ResolveHarmony(
                "saveRequest");

        [HarmonyPrefix]
        private static bool Prefix(
            IfceRef0012.IfceRef0043 __instance,
            Il2CppSystem.Action<IfceRef0012.IfceRef0195> __0)
        {
            if (ReplayResultWrites.ProtectSave(__instance?.Pointer ?? System.IntPtr.Zero,
                __0?.Pointer ?? System.IntPtr.Zero))
                return false;
            if (!AutoplayScoreGuard.FreezeActive)
                return true;
            try
            {
                __0?.Invoke(IfceRef0012.IfceRef0195.IfceRef0383);
            }
            catch (System.Exception exception)
            {
                ChartExtMod.Log.Error(
                    "[ChartExt] autoplay save callback failed: " +
                    exception);
            }
            return false;
        }
    }
}
