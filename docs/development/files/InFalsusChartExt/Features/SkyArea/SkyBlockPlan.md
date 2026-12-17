# SkyBlockPlan.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyBlockPlan.cs`
> SHA256：`47E68C69A12AD2406F222566435235946F98F819BE630E9A1F1A958FC087EBE0`
> 代码行数：1188

## 2026-12-13 天空镜像与自动判定

原生条带不再保留自绘残像。BombAreaPassedRecords 作为已反馈的最大点序号加一，BombAreaFailed 表示最近点雷区未触发，非跨点锁存。最后一点结束，验证红色恢复和多次切换。

## 2026-12-17 天空区、Line 和 SHOWTEXT

ExcludeVisualMembers 按最终视觉列表顺序重编 VisualIndex，移出项复位为 -1。重复剔除不改变判定索引和成员。验证首、中、尾移除及空集合。
