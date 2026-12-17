# SkyVisualWindowIndex.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyVisualWindowIndex.cs`
> SHA256：`EF4A539A705A48271BAB21AED453DBA4422C1B3966DC2CD6994C950D336C2E57`
> 代码行数：151

## 职责与复核范围

按当前谱面和时间查询显示窗口、独立时钟或运行槽。核重进、边界时间、负速与对象复用，避免每帧重建全谱索引。

相关类型包括 SkyVisualWindowIndex, Window, Node。

复核入口包括 ClockAt, Midpoint, Build, Query。
