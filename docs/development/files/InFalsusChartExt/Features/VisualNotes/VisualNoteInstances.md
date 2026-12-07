# VisualNoteInstances.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/VisualNotes/VisualNoteInstances.cs`
> SHA256：`FA590540810A065BCEF5E2E4DA3F3C4C9AD8CA3B4E4C0035902CD49E9D416EBD`
> 代码行数：595


## 2026-12-02 持续数学与编辑链修订

职责/本轮变化：仅VisualHoldNoteInstance迁移完整独立Hold布局/初始化/网格/UV/退役。克隆组件禁用后不再调用原_cZ或Start，原素材只读，原指南设置沿已核_AZ调用。NoInput按authored消费的累计段距，NoClip不消费，位置始终有符号W；原生正常Hold和其它Visual类型保持。三自有Mesh完整Dispose，材质仍由原自有实例OwnedMaterials归属。路径与几何只由VisualChart明确Hold目标调用，不写判定/编译记录。加载时建缓存，固定缓冲更新，暖NoClip只动root；测试实际模型恒速对照、跨速/折返/停速/重进及用户GPU。

纯视觉 Tap/Bomb 的本体和附在同根的原层统一使用组姿态。Flick 明确提供的角度保持原算法与优先级，已有自绘 Flick 实例在省略角度时读取当前 TGA。原始空间锚点和有符号深度、可视边界、角度为零的结果、曝光和生命周期原样交给已有实例。
