# FmodExports.cs

> 源码：`InFalsusChartExt/CustomSong/Audio/FmodExports.cs`
> SHA256：`00DF63DEF7BE1BFA7ED29D2996CEBEF572A48784B57782B1AE797503D2B7DEF1`
> 代码行数：326

增加 FMOD CreateSound 内存 PCM 入口，沿用同一已加载库导出解析。现有音频替换逻辑继续消费原有接口。

## 2026-12-10 回放定位与 SETCOLOR

按实际 FMOD 声道取得父组、DSP 时钟、延迟、采样率及位置读回，供回放定位使用。
