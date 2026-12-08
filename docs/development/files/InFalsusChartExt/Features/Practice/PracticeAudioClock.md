# PracticeAudioClock.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeAudioClock.cs`
> SHA256：`CF08123D04D1BD4A0ABE80C94656BAB2821BAAD957C6235F2920D3466CF4B69E`
> 代码行数：64

## 独立练习的设备音频时钟

使用同一设备的源标记、输出采样帧及当前自有通道测得的延迟。输出尚未到可听帧、回退或计算溢出时拒绝发布谱时。推进依当前采样率和倍速，暂停由会话传入冻结的谱时。无 FMOD、系统时钟、Unity 或音源依赖。实际监听延迟须由运行宿主提供。
