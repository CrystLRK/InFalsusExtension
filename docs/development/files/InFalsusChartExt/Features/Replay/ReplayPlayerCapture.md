# ReplayPlayerCapture.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayPlayerCapture.cs`
> SHA256：`70E1FFFFBEE8C0145343A36E50C7FC03CFDBF744BC196ACA433692AE0769EF00`
> 代码行数：279

普通自制玩家局已完成安装之后，可由明确注册的原消费观察源绑定录制。起曲与即时重开均从实际目标场景交接；本类限制普通人工 Freeplay，核当前冻结库、ChartRuntimeFrame、判定者、玩家及编译身份。后续只在接收初次真实消费前开启录制，扩展 Skynote 分相位接在原自有消费者。

原生来源须提供有界值化输入，暂停／重设，及同次原生 tick 的强填前收束快照和真实终止分支。关闭、替换、辅助、失败或身份失效作废自有 Attempt。完全满足门禁后沿 ReplayAutoRecording 异步原子写入 ReplayLibrary 的本地目录。没有注册全量原生观察源时，起曲调用不创建录制，F8 自动录制开关无显示。

已绑定在当前线程的手动自由游玩来源，可通过订阅实现 IReplayNativeInputReceiptSink 接收已有 _Oz 前后置观察到的原判定消费状态。订阅另需提供事件来源、重锚及自然结束证据。

在原生判定前允许已安装的来源取得首样，并从已有 Unity 帧边界派发同一局终点观察。实例、线程和正式进度所有权保持隔离，各记录步骤明确回报成功才继续。
