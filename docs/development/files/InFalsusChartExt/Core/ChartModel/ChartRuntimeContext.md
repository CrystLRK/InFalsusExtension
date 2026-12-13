# ChartRuntimeContext.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Core/ChartModel/ChartRuntimeContext.cs`
> SHA256：`BCD0C0C602A77FF3FBD4EB496733E43AD008093E9AA45355E736169096168071`
> 代码行数：169

## Skynote 当前实现（2026-11-29）

Skynote新增独立Plan/描述符及0x04000000入口。两个编译流程在分区前提取天空几何，分区后绑定正常ID并准备lane1/width1的单Tap记录；noinput/noclip由Skynote完整视觉所有者持有，不进入普通视觉/记录。Ingress→冻结schema→每局新图→RuntimeFrame转交完整计划；运行指针不进冻结快照。SkynoteJudgment采用独立含边界±50ms单档大EXACT，过早输入忽略，晚于50ms才Miss。普通对象无标记时原流程保持。计划建立为线性/排序，判定纯函数无分配；测试映射Skynote独立状态机、编译/快照及双加载器。

## 类型、方法与配置入口

- 第6行：`internal sealed class ChartRuntimeFrame`
- 第19行：`internal void Dispose()`
- 第37行：`internal static class ChartRuntimeContext`
- 第49行：`internal static void Begin(ChartIngressResult ingress)`
- 第55行：`internal static ChartRuntimeFrame Prepare(`
- 第82行：`internal static void InstallPrepared(`
- 第100行：`internal static void DiscardPrepared(`
- 第109行：`private static void LogCurrent()`
- 第129行：`internal static void ResetForChartSwitch()`
- 第135行：`private static void DisposeCurrent()`

## 2026-12-13 跨侧键初始化

CrossingsRestored 只属于本次 ChartRuntimeFrame。编译开始重置，目标全部恢复后置位。切谱随帧释放，无跨局地址。
