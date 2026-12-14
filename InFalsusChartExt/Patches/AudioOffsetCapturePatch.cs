using System.Reflection;
using HarmonyLib;
#if MELONLOADER
using IfceRef0002;
#elif BEPINEX
using IfceRef0003;
#endif

namespace InFalsusChartExt
{
    [HarmonyPatch]
    internal static class AudioOffsetCapturePatch
    {
        [HarmonyPrepare]
        private static bool Prepare() =>
            NativePatchTargetResolver.IsAvailable("audioFactory");

        [HarmonyTargetMethod]
        private static MethodBase TargetMethod() =>
            NativePatchTargetResolver.ResolveHarmony("audioFactory");

        [HarmonyPostfix]
        private static void Postfix(IfceRef0027 __result, bool __6)
        {
            if (!__6) AudioOffsetRuntime.Register(__result);
        }
    }
}
