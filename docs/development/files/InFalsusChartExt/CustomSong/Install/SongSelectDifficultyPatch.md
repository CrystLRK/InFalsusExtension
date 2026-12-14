# SongSelectDifficultyPatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Install/SongSelectDifficultyPatch.cs`
> SHA256：`09EFD2D5A53FFA9DC4C4DA1A5F54B9B8FEE0CAD2BB998F9401B136BA2CE91062`
> 代码行数：104

## 1.0.0 普通选曲难度外观

原 _MN 前置预览更新保持。成功返回后将实际实例与 SongId 交给局部外观消费者，失败返回继续保持原绑定。无新的原生 detour。

## 4fc930a 实机反馈修订

现有 _MN 前置先解绑大卡和四槽的扩展外观，后置依据原调用结果取当前曲。小卡 _tS 仅在自身绑定前后通知外观模块，未接管原导航。

## 0591d3d 实机反馈修订

MainActionButton._Yl 的前后通知用于同一 SongSelectScene 的实际开始按钮。切曲入口 _MN 仍负责原选曲过程及现有信息绑定，未选用的原版 MainActionButton 始终走原流程。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0071`, `IfceLookup0072`, `IfceLookup0073`, `IfceRef0056`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
