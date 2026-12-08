# ReplayNativeGroundReceipt.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayNativeGroundReceipt.cs`
> SHA256：`CEE35EF3F269D81B614A38485AF1CD6B91389A04A3E35C5E8B892DFF4BA68611`
> 代码行数：179

沿现有 AutoplayOutcomePatch 的 _Oz 前后观察当前手动玩家已绑定判定者。每个返回的调用交付同一原生输入所有者的前后值，包括六槽的按压、按住、已消费位和原事件时，以及裁切后天空横坐标与两边滚动方向量。按压的新消费通过前后位变化判断。保持调用次序及原调用时间，不从状态变化猜键释放事件、指针来源、触控或周期标签；方向量不是可重建的样本队列。无活动源时无原生读取。

同一判定调用额外携 _sg._A 原地面输入时钟。普通地面来源先绑定局，再取得完整已应用收据；暂停、换代及异常破坏收据时关闭自己的录制。
