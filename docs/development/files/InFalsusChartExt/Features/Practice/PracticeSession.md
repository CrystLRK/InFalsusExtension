# PracticeSession.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeSession.cs`
> SHA256：DD4CD3E8C861DE49589A0B8071B2740286194FEF415552C231C48756546E3C242
> 代码行数：301

会话的音频来源携 PracticeAudioAsset，原路径形式继续委托给该接口。选段、定位、重试和速度变更使用同一次私有请求及其源、偏移和 DSP 延迟。只有候选成功才切换，迟到或失败保留当前尝试。退出释放自有输出。
