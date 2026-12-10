# ReplayWatchPointer.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayWatchPointer.cs`
> SHA256：`D3A7D94C5A60CF8DDEFA3C890C542878569D3C0E9CA01D66FA984C45AC2316DC`
> 代码行数：143



## 2026-12-10 回放定位与 SETCOLOR

原始事件记录一次手势对应的鼠标、最新位置和松手，退出和播放依同控件点击结束。
## 回放控制栏与末尾停留（2026-12-10）

在现有原始输入订阅直接读取回放本局空格按下边沿。时间轴手势保留设备及捕获状态，±5 秒按钮沿同一控件按下与松手规则。
