# ReplayRecordingSession.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayRecordingSession.cs`
> SHA256：`448FDADCF80207B11DE039CB21ECCFACE4C8FC78839855BBAF1C9497D9DFA77F`
> 代码行数：113

一个 ReplayRecordingSession 对应一个由宿主认证的玩家局。宿主必须把实际消费之后的值与相位传给此对象。挂起时丢弃到达的值，消费方确定释放/重新锚定后才写显式片段并恢复。同局重复挂起、重开或中退作废旧对象，尚挂起时收到终局也拒绝发布。对象没有原生引用或全局状态。

TryFinishNormally 由正常完成的宿主回调调用，只可成功一次，移交只读录制及入局时复制的玩法参数。ReplaySave 的 codec 在发布线程仅可读取值。发布沿 ReplayFile 的同目录临时文件及原子重命名，成功不会重复写盘，并发要求最多一条活动发布；发布异常允许调用方针对同一已终局数据重试。生产宿主、设置与调度器仍待原生证明，当前由外置测试调用。

录制容量从文件限制派生；追加均摊 O(1)，完成时 O(n) 快照，磁盘只在专属发布调用使用。读取、记录、写盘均没有成绩/奖励或游戏状态写入。测试证据在 implementation/assist/recording-lifecycle，回退 def8fe8。
