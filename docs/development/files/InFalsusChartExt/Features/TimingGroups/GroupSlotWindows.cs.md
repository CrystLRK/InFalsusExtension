# GroupSlotWindows.cs

> 源码：`InFalsusChartExt/Features/TimingGroups/GroupSlotWindows.cs`
> SHA256：`9685571D24AAC51474D85E7CDD3966731BAE30954C5D8319F9414D7E4718158E`
> 代码行数：90

## 职责与复核范围

按当前谱面和时间查询显示窗口、独立时钟或运行槽。核重进、边界时间、负速与对象复用，避免每帧重建全谱索引。

相关类型包括 GroupSlotWindows。

复核入口包括 Reset, Ensure, Taps, Native, Position, Ordered。
