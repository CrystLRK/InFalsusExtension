# VisualNoteInstances.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/VisualNoteInstances.cs`
> SHA256：`CABBAF082A7D84DE7A202C7DAF7969D5EAF39320F9FA235586AA3892EEE6FADF`
> 代码行数：894

## 2026-12-02 持续数学与编辑链修订

职责/本轮变化：仅VisualHoldNoteInstance迁移完整独立Hold布局/初始化/网格/UV/退役。克隆组件禁用后不再调用原_cZ或Start，原素材只读，原指南设置沿已核_AZ调用。NoInput按authored消费的累计段距，NoClip不消费，位置始终有符号W；原生正常Hold和其它Visual类型保持。三自有Mesh完整Dispose，材质仍由原自有实例OwnedMaterials归属。路径与几何只由VisualChart明确Hold目标调用，不写判定/编译记录。加载时建缓存，固定缓冲更新，暖NoClip只动root；测试实际模型恒速对照、跨速/折返/停速/重进及用户GPU。

纯视觉 Tap/Bomb 的本体和附在同根的原层统一使用组姿态。Flick 明确提供的角度保持原算法与优先级，已有自绘 Flick 实例在省略角度时读取当前 TGA。原始空间锚点和有符号深度、可视边界、角度为零的结果、曝光和生命周期原样交给已有实例。

自绘 NOINPUT/NOCLIP Hold 已接组 flight。在原目标克隆头移动并保留原引导锚，ABC 以其实际 Mesh→Track 父级换算只变换原有纵向分量，圆/侧截面保持，折返剪裁、UV、长度和材质仍用原值。法线按该形变的余因子处理，逆向保持绕序，完全停速的短头保持原形。缓存包含局部姿态增量，零角分支不进入父级矩阵，不创建资源、不操作原生 Hold 或判定。

## Extension 1.0.0 独立 Tap 的分组透明度

- 中央单宽和跨宽 Tap 只有本体。左右侧轨各有两片引导。目标组的独立 Tap 创建后记录自有材质，各层沿同一时间组数值淡出。本体保留原本的出场淡入，两片引导分别保留自己的基础透明度及原启用条件。只接受当前 Steam D3D11 所用的透明 Unlit 材质组合。

纯视觉 Bomb 使用自己的 Bomb 贴图材质。目标组内的左右 Bomb 另持有两片引导材质，与同组本体一起淡出；中央 Bomb 只处理本体。仍沿原位置、持有和退场流程。

## 2026-12-08 分组透明度

纯视觉与 3D Flick 已接共用输出函数。纯视觉 Hold 保留同一三片布局、原 UV 及既有角度，在三片网格准备完后只调用一次透明度输出。普通 Flick 的嵌套实例关闭重复写入，由其外层所有者统一处理地影。

## 2026-12-10 回放定位与 SETCOLOR

本回放的暂停 Hold 在原独立三片布局上固定无历史裁剪。

## 2026-12-12 练习控制四项反馈修订

独立绘制 Hold 的几何仍按现有路径和速度计算，仅将当前练习的原始轨道深度交给 SetVisual 计算纹距，非目标局沿用帧深度。

## 2026-12-13 HUD、自由地键和自动游玩

自由 Tap、Bomb、Hold 取一轨宽素材并只作横向缩放。实玩长条读取自身判定状态切换按住材质，预览不读取。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `OwnedTapAlpha`。仅用于自有 Tap 透明度，保留渲染器层级和 D3D11 检查。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0012`, `IfceRef0021`, `IfceRef0024`, `IfceRef0028`, `IfceRef0222`, `IfceRef0223`, `IfceRef0252`, `IfceRef0253`, `IfceRef0254`, `IfceRef0255`, `IfceRef0380`, `IfceRef0382`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
