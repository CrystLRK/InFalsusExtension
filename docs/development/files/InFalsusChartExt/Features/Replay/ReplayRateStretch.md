# ReplayRateStretch.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayRateStretch.cs`
> SHA256：`1A9D56FA01FCB7F3DA5921FADF14BF0B60EF8162D960529A65C6A75FEC626899`
> 代码行数：132


## 2026-12-11 回放倍速

以连续谱面名义源位置生成重叠波形，所有声道共用搜索位置，跨声音块保持衔接。

## 2026-12-11 回放倍速

声音块交错前后只复用预分配的源窗、重叠窗及当前输出。

## 2026-12-12 练习与回放控制改版

处理极大倍率时限制下一次源帧坐标在可读末端以内，沿用保音高拉伸算法。
