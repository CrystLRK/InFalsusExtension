# ReplayRateDecoder.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayRateDecoder.cs`
> SHA256：`9F7C94465C5F6C7C11156B0046C835DE70C60164CBD529D1803CD3BE326F0B3F`
> 代码行数：111


## 2026-12-11 回放倍速

通过用同场景 FMOD 开启独立只读 PCM 解码句柄，把有限缓存换算到混音采样率。

## 2026-12-11 回放倍速

首次准备和索引窗超出时均填充解码缓存，EOF 时以实际已读样本为准。
