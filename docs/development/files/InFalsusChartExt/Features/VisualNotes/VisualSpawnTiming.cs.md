# VisualSpawnTiming.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/VisualSpawnTiming.cs`
> SHA256：`B61F25B72A2D1760D349D5D99C024E54A856DD48E7057EB15B8EA8EB32B20215`
> 代码行数：117

## 职责与复核范围

按当前谱面和时间查询显示窗口、独立时钟或运行槽。核重进、边界时间、负速与对象复用，避免每帧重建全谱索引。

相关类型包括 VisualSpawnTiming。

复核入口包括 IsFiniteTime, MaxLeadMs, IsBoundsVisible, ResolveCullCamera。
