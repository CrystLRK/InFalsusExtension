# ReplayDiagnostics.cs

> 源码：InFalsusChartExt/Features/Replay/ReplayDiagnostics.cs
> SHA256：`4FF2E4DEB3B2B712B6CF5AA53BD99CD79FBE582DC7CFC3C664FAA39B66673B26`
> 代码行数：180

## 2026-12-14 字形及录制诊断

每次安装单独记录准入、首错、末次判定和 12 ms 以上最慢八帧。仅保存数值和固定状态，不持有游戏对象，不在输入回调写日志。测试正常、取消、重开、长谱、GC 与统计封顶。

独立观看标记为 watch，测试结算与回放场景切换。

谱面安装时不读取原生场景对象，避免准备期耦合。额外记录最后一次略过的门禁。
