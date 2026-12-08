# ReplayPlayback.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayPlayback.cs`
> SHA256：`39CABBFDB89A72395E32CD8771D7C0E9FE4BBA2A1C96A2D86E67238C0691AF78`
> 代码行数：102

## 播放会话的文件入口和消费游标

复用 ReplayFile，逐文件要求谱及判定版本匹配，再比较调用者提供的玩法参数。打开成功才持有只读轨迹。独立宿主仅可接管仍在起点的游标一次。读取按文件消费顺序，每次只接受当前索引的明确确认。分段和时间回退保留，取消或读完即释放轨迹引用。无运行时输入、正式成绩或跨会话调用。文件读取离开热帧，游标操作每次 O(1)。
