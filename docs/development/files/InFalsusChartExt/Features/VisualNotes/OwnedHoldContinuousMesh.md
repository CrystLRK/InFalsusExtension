# OwnedHoldContinuousMesh.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/OwnedHoldContinuousMesh.cs`
> SHA256：`7F2353689F509156D498540FC14DE9AAB836D277647EAD3B3B02364EA3192D92`
> 代码行数：68


## 2026-12-02 持续数学与编辑链修订

职责：当前Hold _bZ/_Zz完整准备复制体及自有Mesh资源生命周期。仅读当前克隆目标的源asset顶点/法线/三角，按真实中心/头maxZ或体minZ重心化；BackUV来自originalBackMesh，缓存三段长度。新Mesh/固定原生数组/克隆材质由独立实例拥有，源asset只读；_ModulateProgress/_Held维持未接中状态，NoInput贴图准备继承现有复制。每次只上传状态变化，精确自有顶点bounds，不扩大隐藏范围；Dispose解绑/销毁自有mesh。普通原Hold/对象池不调用，用户实机GPU仍待验。
