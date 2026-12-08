# PracticeChartRun.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeChartRun.cs`
> SHA256：`566609DFF0B25780EEB8FC343840CA28B0591CAA8A008EDC6A5D0913C2265643`
> 代码行数：58

## 职责与生命周期

独立练习玩法进入后持有自制谱的 ChartSource 和一份 PracticeSession。选段或拖动松手生成暂存请求。提交时按同一个请求先生成私有尝试谱面，再用实际难度音频路径和该尝试的 AUDIOOFFSET 准备私有流与时钟。只有音频准备成功才发布新的活动谱；准备失败和迟到请求保留已经活动的谱、音频及位置。退出先停止会话声道再释放 BGM 快照租约。播放中查询 ActiveChart 不分配；切段要有一份新私有谱面和短暂的备用音频资源，未在游戏中测大谱的峰值。正常选曲、正式局、成绩和奖励不经过此所有者。玩家按钮、实际画面与判定消费者仍需接通。
