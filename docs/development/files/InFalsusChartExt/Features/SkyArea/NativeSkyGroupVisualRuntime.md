# NativeSkyGroupVisualRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SkyArea/NativeSkyGroupVisualRuntime.cs`
> SHA256：`151992131ED9728EBD50DADABF62C52A322A860C556A260D67582FA00B21D538`
> 代码行数：514

## 入口与显示所有权

Track.Update 现有前置收回上一帧的目标显示。现有后置先从本帧天空出场列表认领原生池中的目标，等该帧颜色和原设置更新完成后提交独立画面。目标为具有非零时间组角度或被 alpha 明确指定的非主组。已经从原生生成列表移走的自绘 SkyArea 和 BombArea 留在原扩展绘制入口。

对命中的原生实例，本体、地影和现有括号一起准备。画面使用原组件最新的 Mesh、可见状态、单材质、属性块、排序和渲染层。副本只读取原 Mesh。角度将原深度映射到组角轴，保持该深度处的横截面和原判定平面。地影沿投影轴保持地面平面。括号只按同一组角移动位置，保留其原定向。Alpha 在副本自己的材质或属性块生效。透明度为 255 时仍使用这一绘制路径。

## 原生访问与退出

ABI 限 Steam GameAssembly 0314ADAE…AB98F。Track.Update 只在调用 _gBA 后消费天空列表。_gBA 的 case 9、本体 _UMA，和 case 10、地影 _vMA，均采用当前 _QXA 的同 ID 租约。若 case 9 的原 0x2000 标志和 runtime lead > 5，按左、右顺序从 _sMA 取用一对括号，全部括号的当前 FIFO 数量应与出场列表推导出的匹配。使用本帧还原前的 runtime lead 检查。原出场、缓存、命中、计分和完局继续由自身路径运行。

只有副本齐备才临时关闭该对象原 Renderer 的画面提交。源实例无效、队列不一致或材料不支持时继续原画面。副本按原本体池的已见对象复用，按换代或场景退出释放。原 Renderer 限已实际接管的层，下一次原 Track.Update 之前恢复。无新 Hook、无多次绘制、无顶点缓冲副本。每帧遍历本来要绘制的天空列表及有目标时的括号队列。双端真实调用及帧耗由集成构建、用户实机验收确认。

验收映射为混合时间组、谱末原生整串、原生正速和停速、同帧多个括号、Alpha 与组角同时启用、归零后恢复、末尾正常完局和同谱重进。

## 2026-12-13 启动立绘、时间组和连续渲染

仅目标尾段借用已有投影层生命周期，单独关闭地面影子，归还时恢复。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `NativeSkyGroupVisualRuntime`。天空组仍检查 SkyBlock、角度与透明度目标。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0028`, `IfceRef0030`, `IfceRef0222`, `IfceRef0248`, `IfceRef0249`, `IfceRef0250`, `IfceRef0265`, `IfceRef0333`, `IfceRef0346`, `IfceRef0347`, `IfceRef0349`, `IfceRef0366`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 轨道池、HUD 与回放版本提示

ReadBracketQueue 只取 SkyBracket 对应的非泛型池，Capture 复核编译代次、版本和原三元组。只读本帧已有租用，离场重置。核分组角度、透明度与重进。
