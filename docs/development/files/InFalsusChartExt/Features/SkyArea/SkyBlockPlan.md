# SkyBlockPlan.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyBlockPlan.cs`
> SHA256：`54E8E6C92945BC53CA59C769F8CA74F21CD2051EA544D3C49BA43504C65BC278`
> 代码行数：1181

## 2026-12-13 天空镜像与自动判定

原生条带不再保留自绘残像。BombAreaPassedRecords 作为已反馈的最大点序号加一，BombAreaFailed 表示最近点雷区未触发，非跨点锁存。最后一点结束，验证红色恢复和多次切换。
