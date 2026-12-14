# SkynoteJudgePatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/SkynoteJudgePatch.cs`
> SHA256：`1C339AAF8B844DFEBA69C4A559F3150A887F508E0C3F74BA848890EA96BE3A6F`
> 代码行数：16

## Skynote 当前实现（2026-11-29）

Skynote独立运行体：现有judgeOz后置接入，仅绑定目标ID/编译所有者/type1/单记录形状；有界活跃时间窗处理独立±50ms大EXACT/Miss状态。输入只读每帧左键边沿或滚轮并广播同押，失焦/暂停/恢复丢弃。独立复制原生PEA队列适配，失败回滚最终记录，最终成功发Tap事件音效；不写共享输入消费位。新音符不进入普通自动地面队列，全Auto/Engine使用受score guard保护的目标输入。切谱释放记录绑定/队列缓冲，限量英文失败日志。测试覆盖完整掩码/边界、同押/暂停/单记录/Auto、双加载器与用户实机流程。

## 类型、方法与配置入口

- 第7行：`internal static class SkynoteJudgePatch`
- 第10行：`private static bool Prepare() => NativePatchTargetResolver.IsAvailable("judgeOz");`
- 第12行：`private static MethodBase TargetMethod() => NativePatchTargetResolver.ResolveHarmony("judgeOz");`
- 第14行：`private static void Postfix(Il2Cpp_E._VD __instance) => SkynoteRuntime.AfterNativeJudge(__instance);`

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0010`, `IfceRef0026`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
