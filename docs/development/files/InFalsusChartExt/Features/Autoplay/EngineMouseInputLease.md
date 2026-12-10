# EngineMouseInputLease.cs

> 源码：`InFalsusChartExt/Features/Autoplay/EngineMouseInputLease.cs`
> SHA256：F42E69826DF05A29D12B8A46B99DC390A50F8444A6B887377DE63B3B079C154F
> 代码行数：218

当前 GameScene 以 _ivA=true 注册在原版常收列表。ENGINE 在同一个 InputManager 中先挂独立常收接收器并核对注册，再移除本次 GameScene 的常收登记。按键回到原场景的两个公开入口，鼠标波形、按钮和滚轮无游戏接收动作。菜单继续由原派发控制。

验证常收标志和两个键盘虚槽属于独立接收器，四个鼠标槽与置顶标志仍来自原基类。挂接时和释放时读取原常收列表。切换模式后只为仍存活且仍是当前游戏的场景恢复原登记；失败时回滚已完成的交换。未更改全局输入事件或原游戏方法。

托管包装器将常收标志显示为 AlwaysReceiveInputEvents。双加载器的 ClassInjector 按原生名称 _ivA 接入，接管前仍读取实例虚槽确认。
