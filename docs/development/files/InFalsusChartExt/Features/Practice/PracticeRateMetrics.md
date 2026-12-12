# PracticeRateMetrics.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeRateMetrics.cs`
> SHA256：`0068D130C528281A8F8978DC61AAF1BD8819BB9E6EAE7BAF833E3DFB33BE581B`
> 代码行数：166

## 2026-12-12 练习区间、流速与可达分

每次练习倍速流有独立统计对象。后台读块和拉伸、主线程调度和绘制分段累计，每十秒与停止时报告。拉伸包含解码，调度包含排程，不能相加。峰值时间为当时主线程谱时。

## 2026-12-12 练习与回放控制改版

定长缓冲记录慢帧、帧间隔百分位和时钟、判定、反馈的分项耗时。解码与拉伸有交叠，汇总不能将这些时间相加。
