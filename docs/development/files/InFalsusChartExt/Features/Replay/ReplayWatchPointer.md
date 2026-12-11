# ReplayWatchPointer.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayWatchPointer.cs`
> SHA256：`C9F08A4DCCCF4191924554C615A6241BD23879F50991A58344F36CFDF8C9310E`
> 代码行数：149



## 2026-12-10 回放定位与 SETCOLOR

原始事件记录一次手势对应的鼠标、最新位置和松手，退出和播放依同控件点击结束。
## 回放控制栏与末尾停留（2026-12-10）

在现有原始输入订阅直接读取回放本局空格按下边沿。时间轴手势保留设备及捕获状态，±5 秒按钮沿同一控件按下与松手规则。

## 2026-12-11 回放倍速

复用原始事件监听，收集菜单鼠标命中和 Esc、Enter 的独立按键边沿。
