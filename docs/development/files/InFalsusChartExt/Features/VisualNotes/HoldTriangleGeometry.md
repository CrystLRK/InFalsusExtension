# HoldTriangleGeometry.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/VisualNotes/HoldTriangleGeometry.cs`
> SHA256：`7EF028B5CF01B58BA4A7ACD25AE7BE0E85C0040248B7E76512B971381C1AB8CC`
> 代码行数：134


## 2026-12-02 持续数学与编辑链修订

职责：在真实源Mesh三角/法线/UV上完整复制原布局，再在W符号反转截面切分。Slab夹剪保证同一个面不跨折返，不改作者时间/记录；最终纵向SignedWarp，负向段反转绕序并按逆转置修正法线。头/中/尾原UV通道保留，Back按原阈值映射repeat/consumed。固定输出/8点夹剪缓冲，暖更新无分配；单mesh100万顶点预算，退化边界去重避免超容量和重面。只有自有视觉Hold调用。测试源为当前三prefab真实转储，恒速原生合同与跨速/折返/停速/暖分配。

自绘 NOINPUT/NOCLIP Hold 已接组 flight。在原目标克隆头移动并保留原引导锚，ABC 以其实际 Mesh→Track 父级换算只变换原有纵向分量，圆/侧截面保持，折返剪裁、UV、长度和材质仍用原值。法线按该形变的余因子处理，逆向保持绕序，完全停速的短头保持原形。缓存包含局部姿态增量，零角分支不进入父级矩阵，不创建资源、不操作原生 Hold 或判定。
