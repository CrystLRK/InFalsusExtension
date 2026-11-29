# OwnedChartIngress.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedChartIngress.cs`
> SHA256：`C0535C7521E81CAEF41FFB153948534A73B2A47F567AE6BE1A7CC1017B3E6736`
> 代码行数：205

## Skynote 当前实现（2026-11-29）

Skynote新增独立Plan/描述符及0x04000000入口。两个编译流程在分区前提取天空几何，分区后绑定正常ID并准备lane1/width1的单Tap记录；noinput/noclip由Skynote完整视觉所有者持有，不进入普通视觉/记录。Ingress→冻结schema→每局新图→RuntimeFrame转交完整计划；运行指针不进冻结快照。SkynoteJudgment完整复制已核_nz的两更新掩码/50、100、200ms分档/final条件。普通对象无标记时原流程保持。计划建立为线性/排序，判定纯函数无分配；测试映射Skynote独立状态机、编译/快照及双加载器。

## 类型、方法与配置入口

- 第7行：`internal sealed class OwnedChartIngress`
- 第10行：`internal OwnedChartIngress(CustomCompileState state) { _state = state; }`
- 第11行：`internal ChartIngressResult NativeOnly(`
- 第32行：`internal ChartIngressResult FromCurrentState(`
- 第60行：`internal ChartIngressPartition PartitionVisualNotes(`
- 第145行：`private bool Contains(`
- 第157行：`private ChartIngressResult NewResult(`
- 第175行：`private void SnapshotNative(`
- 第187行：`private void SnapshotRules(ChartRuntimeRules target)`
