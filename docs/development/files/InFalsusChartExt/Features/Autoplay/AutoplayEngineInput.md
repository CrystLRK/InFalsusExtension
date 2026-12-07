# AutoplayEngineInput.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Autoplay/AutoplayEngineInput.cs`
> SHA256：`557139DDB61A851029EF4417DEE917FD12CD7C2CF5C1A38B933E554958E61960`
> 代码行数：1767

以 Active 中 IsGround/Pressed 的成功写入判据报告占用，未写候选可无原生操作丢弃。Sky 跳过地面 drive/过期和 consume，保留同一原天空定位及 BombArea 避让。Sky 未有目标及 BombArea 时停止空闲归中以避免无对象的模拟使用。跨到 Ground 退役自己的天空手势。

验证见外置 group-visuals 的 SKY ONLY 状态/两加载器测试。真实原生手动按键、判断反馈和帧耗须经用户验收。
