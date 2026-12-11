# ReplayRateStretch.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayRateStretch.cs`
> SHA256：`3C4C3915E395BE93B812EF9ACA0D28BB7298537C88DA2D820AC4EB5EDB7D5B71`
> 代码行数：132


## 2026-12-11 回放倍速

以连续谱面名义源位置生成重叠波形，所有声道共用搜索位置，跨声音块保持衔接。

## 2026-12-11 回放倍速

声音块交错前后只复用预分配的源窗、重叠窗及当前输出。
