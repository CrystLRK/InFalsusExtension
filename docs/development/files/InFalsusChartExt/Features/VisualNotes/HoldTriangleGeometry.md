# HoldTriangleGeometry.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/HoldTriangleGeometry.cs`
> SHA256：`CD277CEE61624D7735EA88DACBE5883D4B700A34E20F470CC5A968CBA6BEF8FD`
> 代码行数：115


## 2026-12-02 持续数学与编辑链修订

职责：在真实源Mesh三角/法线/UV上完整复制原布局，再在W符号反转截面切分。Slab夹剪保证同一个面不跨折返，不改作者时间/记录；最终纵向SignedWarp，负向段反转绕序并按逆转置修正法线。头/中/尾原UV通道保留，Back按原阈值映射repeat/consumed。固定输出/8点夹剪缓冲，暖更新无分配；单mesh100万顶点预算，退化边界去重避免超容量和重面。只有自有视觉Hold调用。测试源为当前三prefab真实转储，恒速原生合同与跨速/折返/停速/暖分配。
