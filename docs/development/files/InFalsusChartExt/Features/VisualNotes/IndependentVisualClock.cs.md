# IndependentVisualClock.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/IndependentVisualClock.cs`
> SHA256：`B33101EA5BF2D0CC0BB390FE3F17960E3A9C9886328340F7F16A4B898243022E`
> 代码行数：91

## 职责与复核范围

按当前谱面和时间查询显示窗口、独立时钟或运行槽。核重进、边界时间、负速与对象复用，避免每帧重建全谱索引。

相关类型包括 IndependentVisualClock。

复核入口包括 ReadInitialGlobalSpeed, Configure, VisualTimeMs, ResetForChartSwitch, EnsureInitialSpeed, Validate。
