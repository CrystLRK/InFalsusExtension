# RehearsalPcmDecoder.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Audio/RehearsalPcmDecoder.cs`
> SHA256：`3682ACBFBB3FB846EAB6DE4D79C6ED26738051996F558D163984557B29C44215`
> 代码行数：189

Windows Media Foundation 只解码同一 MP4 第一音轨，按实际样本时间戳对齐有界 16 位 PCM。后台租约、取消、COM 对象和 MF 会话独立收束，保留 64 MiB PCM 上限。
