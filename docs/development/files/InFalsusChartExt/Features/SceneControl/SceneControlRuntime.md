# SceneControlRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SceneControl/SceneControlRuntime.cs`
> SHA256：`B1D8065EC57FF13B491B191B77D8B8209D699AAE22D60A789338B0E8AEB8F442`
> 代码行数：1228

## 现行职责（2026-12-01）

F01/F05：只保留自有角色目标缓存与有界失败上下文，退役无调用的宽泛扫描/旧fallback。

## 入口、数据流、所有权及生命周期

Tick独立fadeGeneration与Track/master/notes实例绑定；Gather只委托TrackFadeTargetPolicy，不再保留会重引入判定线的旧fallback。原alpha、小节线/阴影、材质准入及自有材质还原保持。

## 性能、原生边界与测试映射

T01目标27/保护49角色边界、同owner换代；T02去重上限/ASCII/未知组合拒绝。没有逐帧层级字符串或GPU取证，原策略字节不变。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责（2026-12-01）

F01/F05：自有轨道角色筛选与失败上下文，材质/变体门禁保持。

## 入口、数据流、所有权及生命周期

Tick独立fadeGeneration避免EnsureTimeline提前更新共用generation而漏刷新；Track/master/notes实例换代重新建缓存，旧材质仅自有替换时恢复。真正失败才附32条以内一次上下文。

## 性能、原生边界与测试映射

T01实际轨道角色正/反向分类、同Track换代与新实例、T02失败去重/ASCII；正常帧无层级字符串构造。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责（2026-12-01）

F01/F05：轨道淡出改用角色目标缓存，原alpha/独立小节线/阴影和材质安全准入保持。

## 入口、数据流、所有权及生命周期

Tick核Track实例、master实例、notes实例及谱代次后重建目标；GetFadeMaterial拒绝原态保留并附有界上下文。只还原自己替换的材质，不退回全场目标扫描。

## 性能、原生边界与测试映射

T01/T02：真实资产目标与材料拒绝合同、恢复/切谱/重载；TrackFadeShaderPolicy生产代码完全保持。无逐帧层级字符串，缓存身份检查固定开销。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 当前职责与入口（四项修复）

自有trackdisplay复制材质按实际Shader合同准备；alpha1恢复，原生已换材质时不拿旧引用覆盖。

入口：ApplyRenderer、GetFadeMaterial、RestoreRendererMaterial、ClearTrackTint。

## 状态、所有权和性能

源材质不改，只有仍持有本Mod复制材质的renderer可恢复；成功/拒绝缓存每source有界，切谱清理。

## 原生与测试边界

F03/T07-T08、T12；8个实际材质方法40检查（Unity模拟）。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 2026-11-30 四项修复实施

F03：复制前按实际Shader合同准入，Lit不添加缺失透明关键词；完整混合由自有Policy准备，失败按source限次。alpha1恢复自有替换，清理只恢复仍持有自有材质的renderer，原生替换不会被旧材质覆盖；源材质保持，缓存切谱释放。

## 2026-11-30 四项修复实施

F03性能自查：真实不支持source负缓存至本代退役，避免每帧重复读关键词/分配字符串数组；pending仅限次提示但仍可就绪后继续。正常材质克隆缓存和原生替换恢复合同保持。

HIDEGROUP 预处理只收合法非主组，所有隐藏查询对 0 返回 false。TRACKDISPLAY 和 SCREEN 沿既有时间线。

## 2026-12-12 练习与回放游标、预览表演

预览从已编译谱面事件查询目标组显隐，SCREEN 由预览帧负责当帧输出。

## 2026-12-13 HUD、自由地键和自动游玩

切换谱面时清空 HUD 时间线并释放显示副本。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0030`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-18 Steam 1.5.0b 五项修订

新模板在 Track.Update 之后按源材质复用 FadeSync。ApplyRenderer 首次复制，SyncFadeMaterial 每帧同步源属性并重建透明状态，应用本次源色与透明度。恒定淡出仍同步，换材质重新识别。失败或回正仅归还仍由模组持有的副本，不清原生属性块。DestroyFadeMaterials 随轨道或谱代结束清空缓存。旧模板不变。
