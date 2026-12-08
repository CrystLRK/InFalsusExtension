# PracticeField.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeField.cs`
> SHA256：`FDB6958A6D390E4000AC7A0CD8A21D1983B70D4FD0AA4B2B478857CB816D52A9`
> 代码行数：217

独立投影视口使用每个练习时间组的有符号积分，对首尾构造有界空间索引并按画面窗遍历，声道谱时同时驱动判定线接近和显示。Tap 消费反馈清理同一局目标；视觉型事件不进入判定。当前呈现为练习专用布局，未实现完整游戏材质、天空/扩展等全部原效果。

普通 Hold 按住显示由同一独立判定状态驱动，过线时体段在练习判定线开始收束。
