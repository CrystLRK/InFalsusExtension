# ReplaySeekAudio.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplaySeekAudio.cs`
> SHA256：`25C5F6926EE2304F8230439BEF4E6A7669DC9E19E0664737345E434A2F107597`
> 代码行数：177



## 2026-12-10 回放定位与 SETCOLOR

冻结、定位与复播均基于当前实际 FMOD 音轨和父组时钟，正偏移静音及尾段由该时钟推进。
