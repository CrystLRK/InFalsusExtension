# PracticeNativeAudio.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeNativeAudio.cs`
> SHA256：`2F760FEA0495E834D454CA494C50A788FF0902A3F0A8EB0F39FDF947F73546D0`
> 代码行数：134

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-12 练习区间、流速与可达分

倍率为 1 时保持原音频。其它倍率每次调度前创建独立统计对象，随拉伸流停止或丢弃。
