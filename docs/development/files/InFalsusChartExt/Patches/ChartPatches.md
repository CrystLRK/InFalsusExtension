# ChartPatches.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/ChartPatches.cs`
> SHA256：`8E914F7013AB539E853867051CA4400A77403A9136CC52E9DAE4A2EB4B666041`
> 代码行数：1463

## Skynote 当前实现（2026-11-29）

Skynote入口/计划提取、原生分区和启动冻结的完整接入。新标记优先保留供独立Plan严格验证；混合Bomb+Skynote标记不能先被旧Bomb剥位后伪装合法，须拒绝，避免两判定所有者分享记录。新音符天空几何独立保存，正常载体固定lane1/width1，noinput/noclip无原生记录；分区映射与组起点完整，启动图与每局实例转交计划。编译后跳过普通GroupedSlots/AutoplayDues并绑定目标运行体。普通无新标记路径保持。测试为源码真实编译/非法混合标记/单记录/快照/三首计数及双loader。

## 类型、方法与配置入口

- 第19行：`internal static class ChartParsePatch`
- 第22行：`private static readonly System.Collections.Generic.List<object> PinnedArrays = new System.Collections.Generic.List<object>();`
- 第26行：`private sealed class GabCallScope`
- 第32行：`private static bool Prepare() =>`
- 第36行：`private static System.Reflection.MethodBase TargetMethod() =>`
- 第40行：`private static void Prefix(ref Il2CppSystem.ReadOnlySpan<byte> __0, string __1, out GabCallScope __state)`
- 第48行：`private static void Postfix(GabCallScope __state)`
- 第52行：`private static Exception Finalizer(Exception __exception, GabCallScope __state)`
- 第60行：`internal static void HookPostfix(ref Il2CppSystem.ReadOnlySpan<byte> __0, ref string __1)`
- 第63行：`internal static void TransformSpan(ref Il2CppSystem.ReadOnlySpan<byte> span, string key, string source)`
- 第884行：`private static void NormalizeGlobalNegativeBpm(`
- 第956行：`private static bool IsCustomChartKey(string key)`
- 第975行：`private static void CaptureGlobalSpeedEvents(`
- 第997行：`private static int CompareTimeAndOrder(`
- 第1004行：`private static int CompareTimeAndOrder(`
- 第1011行：`private static int CompareTimeAndOrder(`
- 第1018行：`private static int CompareTimeAndOrder(`
- 第1025行：`private static int CompareTimeAndOrder(`
- 第1032行：`private static int CompareTimeAndOrder(`
- 第1039行：`private static int CompareTimeAndOrder(`
- 第1046行：`private static float ReadLineFraction(`
- 第1056行：`private static List<long> AddNegativeSkyVisuals(`
- 第1089行：`private static bool HasNegativeSpeed(`
- 第1132行：`private static int CompareTimeAndOrder(`
- 第1139行：`private static int CompareTimeAndOrder(`
- 第1151行：`private static void ReplaceEncodedSpan(`
- 第1166行：`private static void PinSpanArray(object managed)`
- 第1171行：`private static void ReleasePinnedArrays()`
- 第1176行：`private static void EndGabCall(GabCallScope scope)`
- 第1189行：`private static byte[] TryCopy(IntPtr pointer, int length, ref string via, string candidate)`
- 第1206行：`private static string Head(byte[] data)`
- 第1214行：`private static void LogOnce(string source, string key, int length, string head, string status, string extra)`
- 第1229行：`internal static class CompiledRecordWarmup`
- 第1234行：`private static bool Prepare() =>`
- 第1239行：`private static System.Reflection.MethodBase TargetMethod() =>`
- 第1244行：`private static void Prefix(Il2Cppifapp.Game.LogicalNotePlayer __instance)`
- 第1280行：`internal static class ChartCompilePatch`
- 第1285行：`private static bool Prepare() =>`
- 第1290行：`private static System.Reflection.MethodBase TargetMethod() =>`
- 第1295行：`private static void Prefix()`
- 第1310行：`private static void Postfix(Il2Cppifapp.Game.LogicalNotePlayer __instance)`
