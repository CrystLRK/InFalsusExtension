# SkynoteHitGeometry.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteHitGeometry.cs`
> SHA256：`D9A66F0348EC1116BD0910EF5670FCDA921FF7EFFE2FC5C4A7D19081C8B1273D`
> 代码行数：73

## 现行职责（2026-12-01 三角光效同步）

121帧、2ms采样的自有三角光效纯几何。

## 数据流、所有权及生命周期

Build生成同重心外框/内三角/填充/短闪/三向碎片；无Unity原生调用，输出仅供当前owner共享缓存。

## 性能、边界与测试映射

G01全121帧顶点/索引预算、等边/重心、阶段alpha、非退化和缓存内存；暖态只选帧。

仅自有Skynote视觉，不改变原生正常音符/计分/材质/对象池。实机待用户验收，离线模拟与双构建不替代实机。修改前像backups/skynote_triangle_sync_20261201/implementation-before。

## 历史（冲突时以现行职责为准）
