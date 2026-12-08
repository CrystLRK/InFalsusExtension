# IIndependentChartVisit.cs

> 源码：`InFalsusChartExt/Features/Practice/IIndependentChartVisit.cs`
> SHA256：`27A54F506C1E43651F0669B3EEFDE2FD6E62970C18EF5DE75FF32CF356636E58`
> 代码行数：13

选中谱面独立访问的宿主合同。宿主负责帧推进、绘制、失焦及回收；练习访问读取实际键位，回放访问负责通过 IReplayPlaybackHost 消费录制输入。
