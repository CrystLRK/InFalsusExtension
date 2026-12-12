# PracticeRateMetrics.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeRateMetrics.cs`
> SHA256：`DC07B8D586E33E2565913D88E482EB4B9B42D8A78C6725B4280AD584807875B9`
> 代码行数：105

## 2026-12-12 练习区间、流速与可达分

每次练习倍速流有独立统计对象。后台读块和拉伸、主线程调度和绘制分段累计，每十秒与停止时报告。拉伸包含解码，调度包含排程，不能相加。峰值时间为当时主线程谱时。
