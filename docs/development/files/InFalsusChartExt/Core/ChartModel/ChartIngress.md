# ChartIngress.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Core/ChartModel/ChartIngress.cs`
> SHA256：`D3B343E920E5D62BCB94DCD5CC940635AB8B7156FF4E01782E1230749FC6421E`
> 代码行数：247

## Skynote 当前实现（2026-11-29）

Skynote新增独立Plan/描述符及0x04000000入口。两个编译流程在分区前提取天空几何，分区后绑定正常ID并准备lane1/width1的单Tap记录；noinput/noclip由Skynote完整视觉所有者持有，不进入普通视觉/记录。Ingress→冻结schema→每局新图→RuntimeFrame转交完整计划；运行指针不进冻结快照。SkynoteJudgment采用独立含边界±50ms单档大EXACT，过早输入忽略，晚于50ms才Miss。普通对象无标记时原流程保持。计划建立为线性/排序，判定纯函数无分配；测试映射Skynote独立状态机、编译/快照及双加载器。

## 类型、方法与配置入口

- 第7行：`internal sealed class ChartIngressResult`
- 第20行：`internal void Dispose()`
- 第31行：`internal sealed class ChartIngressPartition`
- 第37行：`internal ChartIngressPartition(int capacity)`
- 第52行：`internal static class ChartIngress`
- 第54行：`internal static ChartIngressResult NativeOnly(`
- 第75行：`internal static ChartIngressResult FromCurrentState(`
- 第103行：`internal static ChartIngressPartition PartitionVisualNotes(`
- 第187行：`private static bool Contains(`
- 第199行：`private static ChartIngressResult NewResult(`
- 第217行：`private static void SnapshotNative(`
- 第229行：`private static void SnapshotRules(ChartRuntimeRules target)`
