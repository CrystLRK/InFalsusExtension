# ReplayNativeWatch.Seek.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayNativeWatch.Seek.cs`
> SHA256：`B43AE73F2DD91A66F40F456E9ACC15B5EB43E01E34FA49FEAF645D46F27D717F`
> 代码行数：619



## 2026-12-10 回放定位与 SETCOLOR

本回放的暂停、目标出帧、正向追赶、倒退重建与失败退役共用一套任务状态，绑定真实轨道、音轨和视频。
## 回放控制栏与末尾停留（2026-12-10）

空格、播放按钮和 ±5 秒使用统一暂停与定位状态。未改位置的暂停维持原判定画面，拖动才启动预览。自然完成或提交到末尾时保留会话、声音暂停及退回时间轴的能力。定位阶段输入只读一次，超时记录实际阶段。
