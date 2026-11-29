# SkynoteJudgment.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteJudgment.cs`
> SHA256：`7077EF0A9127A64449EC07EBE628796EEB8417385294B2FA6CC71BB24F9AD0F9`
> 代码行数：38

## Skynote 当前实现（2026-11-29）

Skynote新增独立Plan/描述符及0x04000000入口。两个编译流程在分区前提取天空几何，分区后绑定正常ID并准备lane1/width1的单Tap记录；noinput/noclip由Skynote完整视觉所有者持有，不进入普通视觉/记录。Ingress→冻结schema→每局新图→RuntimeFrame转交完整计划；运行指针不进冻结快照。SkynoteJudgment完整复制已核_nz的两更新掩码/50、100、200ms分档/final条件。普通对象无标记时原流程保持。计划建立为线性/排序，判定纯函数无分配；测试映射Skynote独立状态机、编译/快照及双加载器。

## 类型、方法与配置入口

- 第6行：`internal static class SkynoteJudgment`
- 第8行：`internal static byte Candidate(double relative)`
- 第17行：`internal static bool Step(double relative, bool action, ref byte grade, ref bool final)`
- 第34行：`internal static bool Covers(double center, double width, double cursor)`
