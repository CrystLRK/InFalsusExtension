# VisualNoteInstances.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/VisualNotes/VisualNoteInstances.cs`
> SHA256：`C20F7A61188788713B2688D00D2FE8403BE6F064534B504918BF4DF778CAAA76`
> 代码行数：693


## 2026-12-02 持续数学与编辑链修订

职责/本轮变化：仅VisualHoldNoteInstance迁移完整独立Hold布局/初始化/网格/UV/退役。克隆组件禁用后不再调用原_cZ或Start，原素材只读，原指南设置沿已核_AZ调用。NoInput按authored消费的累计段距，NoClip不消费，位置始终有符号W；原生正常Hold和其它Visual类型保持。三自有Mesh完整Dispose，材质仍由原自有实例OwnedMaterials归属。路径与几何只由VisualChart明确Hold目标调用，不写判定/编译记录。加载时建缓存，固定缓冲更新，暖NoClip只动root；测试实际模型恒速对照、跨速/折返/停速/重进及用户GPU。

纯视觉 Tap/Bomb 的本体和附在同根的原层统一使用组姿态。Flick 明确提供的角度保持原算法与优先级，已有自绘 Flick 实例在省略角度时读取当前 TGA。原始空间锚点和有符号深度、可视边界、角度为零的结果、曝光和生命周期原样交给已有实例。

自绘 NOINPUT/NOCLIP Hold 已接组 flight。在原目标克隆头移动并保留原引导锚，ABC 以其实际 Mesh→Track 父级换算只变换原有纵向分量，圆/侧截面保持，折返剪裁、UV、长度和材质仍用原值。法线按该形变的余因子处理，逆向保持绕序，完全停速的短头保持原形。缓存包含局部姿态增量，零角分支不进入父级矩阵，不创建资源、不操作原生 Hold 或判定。

## Extension 1.0.0 自绘中央 Tap 分组透明度

仅从现有 VisualChart 的 Tap 实例接入。当前实装中央单宽与跨宽为一个自有表面，透明队列 3001、每实例原色、独立最终 Alpha、Forward 不写深度。匹配当前 Steam 与 D3D11 透明 Unlit 材质及其原 pass 合同后，用逻辑组和作者时钟取因子，与原有出场淡入相乘后一次交现有 Tap 颜色写入。原材质、引导设置、定位、寿命和判定继续由各自入口持有。侧轨含两个引导，不进入本条；未知材质和渲染配置沿原。

中央 Tap 的单材质准入与作者时钟乘法由 OwnedCentralTapAlpha 持有，普通时间组副本和纯视觉 Tap 共用。两路都保留各自的原材质缓存与每帧一次颜色提交。

旧主组 Alpha 目标合同已取消。中央 Tap 自有材质入口直接跳过非法目标组，保持原出场值。
