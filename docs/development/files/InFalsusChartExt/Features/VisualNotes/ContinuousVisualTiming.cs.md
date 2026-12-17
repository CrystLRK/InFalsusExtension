# ContinuousVisualTiming.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/ContinuousVisualTiming.cs`
> SHA256：`A7A9E9EF9CC303D708D72439CB1FD735007220AB4AD73E96C2B0A2E16431126C`
> 代码行数：74

## 职责与复核范围

按当前谱面和时间查询显示窗口、独立时钟或运行槽。核重进、边界时间、负速与对象复用，避免每帧重建全谱索引。

相关类型包括 ContinuousVisualMotion, ContinuousVisualTiming。

复核入口包括 TryResolve, TryResolveAt。
