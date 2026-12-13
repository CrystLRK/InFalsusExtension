# FreeGround.cs

> 源码：`InFalsusChartExt/Core/ChartModel/FreeGround.cs`
> SHA256：`C6FEF7B3F37A4A41FB6974D9396AA2FC989F48F6255B44E3EEF1959CCCD37825`
> 代码行数：95

## 2026-12-13 HUD、自由地键和自动游玩

用整数比较每轨与中心加减半宽形成的区间。保留原分数作视觉描述，判定沿用单个原生连续轨道目标，越界归入纯视觉。重排后按旧索引关联，视觉标识第 61 位区分绑定对象。
