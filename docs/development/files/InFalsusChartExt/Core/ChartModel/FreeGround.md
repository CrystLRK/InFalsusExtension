# FreeGround.cs

> 源码：`InFalsusChartExt/Core/ChartModel/FreeGround.cs`
> SHA256：`DDDDE7C6A4D1021D494855E1F1D9CB89B6EC0F5D61CAF13D1244422070DD8735`
> 代码行数：135

## 2026-12-13 HUD、自由地键和自动游玩

用整数比较每轨与中心加减半宽形成的区间。保留原分数作视觉描述，判定沿用单个原生连续轨道目标，越界归入纯视觉。重排后按旧索引关联，视觉标识第 61 位区分绑定对象。

## 2026-12-13 跨侧键初始化

Prepare 在原始分数留存后仅把同时覆盖主轨和侧轨的自由地键的初始化范围收在主轨。Crossings 只认 IsBound 的原始分数，按编译镜像换算。RequireReady 防止用未恢复的轨道交集开局。验证同号纯视觉、贴边、六轨、单侧与镜像。
