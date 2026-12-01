# SkynoteHitGeometry.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteHitGeometry.cs`
> SHA256：`A793E2860BE2BEF62C788485D97C15BF3522107E8E9406C5B1D1466BA8F17061`
> 代码行数：73

## 现行职责（2026-12-01 可见姿态锁定与亮度）

121帧固定预算青蓝三角，按定稿增强亮部、保持外部扩散范围和240ms。

## 入口、数据流、状态与生命周期

主填充.38a、DCFAFF主轮廓1a/内轮廓.85a、柔边.32a；白芯边长.36，前120ms按(1-age/120)^.6退出，碎片.90a。主边.6→2.2、柔边范围/碎片尺寸运动不变，三角重心为0。

## 所有权、原生边界与性能

不触及音符皮肤/原生材质；共享几何只预热，33顶点/69索引，测试121帧alpha/正三角/中心/边界与旧外部范围一致。真实GPU亮度仍待同场景Flick对照。

仅自有Skynote呈现；原判定/计分/音效/皮肤外观与原生正常流程保持。真实Unity/GPU待用户验收。修改前像backups/skynote_pose_brightness_20261201/implementation-before。

## 历史（与现行职责冲突时以现行职责为准）

## 现行职责（2026-12-01 三角光效同步）

121帧、2ms采样的自有三角光效纯几何。

## 数据流、所有权及生命周期

Build生成同重心外框/内三角/填充/短闪/三向碎片；无Unity原生调用，输出仅供当前owner共享缓存。

## 性能、边界与测试映射

G01全121帧顶点/索引预算、等边/重心、阶段alpha、非退化和缓存内存；暖态只选帧。

仅自有Skynote视觉，不改变原生正常音符/计分/材质/对象池。实机待用户验收，离线模拟与双构建不替代实机。修改前像backups/skynote_triangle_sync_20261201/implementation-before。

## 历史（冲突时以现行职责为准）
