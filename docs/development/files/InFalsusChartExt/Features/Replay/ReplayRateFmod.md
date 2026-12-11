# ReplayRateFmod.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayRateFmod.cs`
> SHA256：`B307FB1DE209995FBA756A3CAE86A5CAED78A23DB6D5D865AFC2C4C1BC0BEDD7`
> 代码行数：61


## 2026-12-11 回放倍速

只供回放使用的 FMOD 解码、独立子组和声音块排程入口。录音、本版歌曲和配置不在此入口。

## 2026-12-11 回放倍速

退出时先停止专属子组和其所有声音块，父组仍由游戏持有。
