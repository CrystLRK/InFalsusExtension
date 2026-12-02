# VisualNoteInstances.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/VisualNoteInstances.cs`
> SHA256：`B3A8554D836DE29FBAB63F235CDE457B26D97DC6CBF4E2EB6606AC1B6C66238B`
> 代码行数：577


## 2026-12-02 持续数学与编辑链修订

职责/本轮变化：仅VisualHoldNoteInstance迁移完整独立Hold布局/初始化/网格/UV/退役。克隆组件禁用后不再调用原_cZ或Start，原素材只读，原指南设置沿已核_AZ调用。NoInput按authored消费的累计段距，NoClip不消费，位置始终有符号W；原生正常Hold和其它Visual类型保持。三自有Mesh完整Dispose，材质仍由原自有实例OwnedMaterials归属。路径与几何只由VisualChart明确Hold目标调用，不写判定/编译记录。加载时建缓存，固定缓冲更新，暖NoClip只动root；测试实际模型恒速对照、跨速/折返/停速/重进及用户GPU。
