# PracticeAudioPlayback.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeAudioPlayback.cs`
> SHA256：DDFF29CD473266D8971C1E8DA7C2747024230AEEC737BBECCEB1BB8DA70BEFE84
> 代码行数：289

沿原私有变速链创建 Sound、ChannelGroup、Channel 及保音高 DSP。时长探测和每次尝试使用同一来源。自制流绕过设备原文件系统，原曲流把整曲文件上下文交借用 FMOD System 的现存回调。时长读完立即释放临时 Sound；就绪失败或退出依原顺序停止并释放自有对象。每帧只读设备时钟；不经 GMS 缓存或正式曲声道。
