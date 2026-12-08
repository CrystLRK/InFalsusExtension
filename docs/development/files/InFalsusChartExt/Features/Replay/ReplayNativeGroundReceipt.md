# ReplayNativeGroundReceipt.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayNativeGroundReceipt.cs`
> SHA256：`FD07A091B399F5A9AF77B256F3B9D9723C48D2071652605E33914478BCEBF908`
> 代码行数：154

沿现有 AutoplayOutcomePatch 的 _Oz 前后观察当前手动玩家已绑定判定者。每个返回的调用交付同一原生输入所有者的前后值，包括六槽的按压、按住、已消费位和原事件时，以及裁切后天空横坐标与两边滚动方向量。按压的新消费通过前后位变化判断。保持调用次序及原调用时间，不从状态变化猜键释放事件、指针来源、触控或周期标签；方向量不是可重建的样本队列。无活动源时无原生读取。
