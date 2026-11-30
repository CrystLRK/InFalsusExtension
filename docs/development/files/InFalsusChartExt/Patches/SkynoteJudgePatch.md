# SkynoteJudgePatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/SkynoteJudgePatch.cs`
> SHA256：`1FB78E9E1C9FAA67C9DAC54CAE7754C2B2E1261A8A2310C6AD03C6EE709B22A5`
> 代码行数：16

## Skynote 当前实现（2026-11-29）

Skynote独立运行体：现有judgeOz后置接入，仅绑定目标ID/编译所有者/type1/单记录形状；有界活跃时间窗处理独立±50ms大EXACT/Miss状态。输入只读每帧左键边沿或滚轮并广播同押，失焦/暂停/恢复丢弃。独立复制原生PEA队列适配，失败回滚最终记录，最终成功发Tap事件音效；不写共享输入消费位。新音符不进入普通自动地面队列，全Auto/Engine使用受score guard保护的目标输入。切谱释放记录绑定/队列缓冲，限量英文失败日志。测试覆盖完整掩码/边界、同押/暂停/单记录/Auto、双加载器与用户实机流程。

## 类型、方法与配置入口

- 第7行：`internal static class SkynoteJudgePatch`
- 第10行：`private static bool Prepare() => NativePatchTargetResolver.IsAvailable("judgeOz");`
- 第12行：`private static MethodBase TargetMethod() => NativePatchTargetResolver.ResolveHarmony("judgeOz");`
- 第14行：`private static void Postfix(Il2Cpp_E._VD __instance) => SkynoteRuntime.AfterNativeJudge(__instance);`
