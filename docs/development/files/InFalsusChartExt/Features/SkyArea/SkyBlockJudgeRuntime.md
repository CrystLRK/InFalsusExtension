# SkyBlockJudgeRuntime.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyBlockJudgeRuntime.cs`
> SHA256：`9A427E5A70A6D846B58228EA988320852E63A06E572A71A320A0DE143CB75527`
> 代码行数：1446

分组天空自动命中复用 Autoplay 的天空接管准入，在 ENGINE 接收器未取得归属时不主动命中。普通游玩、Ground Only 和旧 AUTO 语义保持。

## 2026-12-10 回放定位与 SETCOLOR

追赶输入维持实际判定与状态，跳过历史瞬态输出。

## 2026-12-13 天空镜像与自动判定

CollectBombWindow 用按时间排列的本局成员滚动查询。ConsumeLayerRecords 对每个雷区原生到期记录独立调用 BombGrade，含 0.02 容差与上一帧扫过；普通 Auto 给 6，手动及 ENGINE 触碰给 1。入队失败恢复，CommitBombPoint 防旧点覆盖。排除长按反馈。RefreshBombColors 从 _QnA 的天空槽找在场雷区，按最近点更新并在尾点退役。重试和倒退清窗口。验证跨帧、逆序重试、回放、首尾。
