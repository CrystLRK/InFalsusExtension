# SkyBlockRuntimeSlots.cs

> 源码：`InFalsusChartExt/Core/Native/SkyBlockRuntimeSlots.cs`
> SHA256：`1E57F00BB4E786D1DAC2B6C399D04AA2BE9423ADCF5DF599B9F441472A34CB83`
> 代码行数：130

## 职责与复核范围

按当前谱面和时间查询显示窗口、独立时钟或运行槽。核重进、边界时间、负速与对象复用，避免每帧重建全谱索引。

相关类型包括 SkyBlockRuntimeSlots。

复核入口包括 Ensure, IsBound, TryNote, Reset。
