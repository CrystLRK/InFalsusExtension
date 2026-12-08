# OwnedHoldContinuousMesh.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/VisualNotes/OwnedHoldContinuousMesh.cs`
> SHA256：`32DFD021332994521C5877D1183EC94B100844E063F2A35AD118DDDEF2AAC0BC`
> 代码行数：80


## 2026-12-02 持续数学与编辑链修订

职责：当前Hold _bZ/_Zz完整准备复制体及自有Mesh资源生命周期。仅读当前克隆目标的源asset顶点/法线/三角，按真实中心/头maxZ或体minZ重心化；BackUV来自originalBackMesh，缓存三段长度。新Mesh/固定原生数组/克隆材质由独立实例拥有，源asset只读；_ModulateProgress/_Held维持未接中状态，NoInput贴图准备继承现有复制。每次只上传状态变化，精确自有顶点bounds，不扩大隐藏范围；Dispose解绑/销毁自有mesh。普通原Hold/对象池不调用，用户实机GPU仍待验。

自绘 NOINPUT/NOCLIP Hold 已接组 flight。在原目标克隆头移动并保留原引导锚，ABC 以其实际 Mesh→Track 父级换算只变换原有纵向分量，圆/侧截面保持，折返剪裁、UV、长度和材质仍用原值。法线按该形变的余因子处理，逆向保持绕序，完全停速的短头保持原形。缓存包含局部姿态增量，零角分支不进入父级矩阵，不创建资源、不操作原生 Hold 或判定。
