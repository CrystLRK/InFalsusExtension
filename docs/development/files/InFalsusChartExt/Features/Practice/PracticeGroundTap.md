# PracticeGroundTap.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeGroundTap.cs`
> SHA256：`EFC9E4EE3E84DDCC05F8A0DC5D9C55C9A9912C0717C72957E59BB03046484E73`
> 代码行数：56

## 普通地面 Tap 的独立判定

只在练习中接受已分类的普通地面 Tap，使用该音符的原判定时刻和原左右槽边界，从当前有效且未消费的键中取从左至右的第一个。依据 Steam _VD._pz 的类型 1 分支，±25 ms 为 Shiny，±50 ms 为 Exact，±100 ms 为 Near，按早晚分别编码。提前超过 100 到 150 ms 时有可消费键则 Miss，无键继续等待；超过 150 ms 仍等待。晚于 100 ms 为 Miss，有符合范围的键则归还其消费标记。调用侧须每条记录只提交一次，并从当前活动键集合移去用过的键。本类仅判断单个目标，正式键输入、音符先后消费、原生判定或结果对象均不调用。Bomb、Skynote 和非地面均由 PracticeAttemptChart 明确排除。

处理每个 Tap 检查最多六个槽，无分配。普通游戏没有挂接，按键／触控映射、同时间多个目标的顺序、Hold／天空判定和真实反馈尚待独立宿主。

输入按压沿与 Hold 持续状态分离。Side 仅供自有候选列表按侧轨组织。
