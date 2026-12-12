# FmodExports.cs

> 源码：`InFalsusChartExt/CustomSong/Audio/FmodExports.cs`
> SHA256：`09360D9D6CC258D52278DA639CFFC73E1A71BC3E3486E88B2F0AD501066B0372`
> 代码行数：329

增加 FMOD CreateSound 内存 PCM 入口，沿用同一已加载库导出解析。现有音频替换逻辑继续消费原有接口。

## 2026-12-10 回放定位与 SETCOLOR

按实际 FMOD 声道取得父组、DSP 时钟、延迟、采样率及位置读回，供回放定位使用。

## 2026-12-11 练习与存取区间

允许调度拥有者读回 FMOD 的实际首尾样本，兼容现有仅取起点的入口。
