# BombJudgeRuntime.cs

> 源码：`InFalsusChartExt/Features/Bomb/BombJudgeRuntime.cs`
> SHA256：`5811059BD42B12A8F3D43F1C7CA7E2C953676B31E8FFF0236635194CE8C35C87`
> 代码行数：564

## 2026-12-13 HUD、自由地键和自动游玩

自由地雷以本次与上次覆盖轨位集差识别新按下。旧地雷仍沿用整体按住状态。

## 2026-12-14 本轮变更与验证

AfterNativeJudge 建活动项前跳过本局无轨 Bomb，交由 OutsideGround 结算。验证同刻真轨按下不会触发界外地雷。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0038`, `IfceRef0001`, `IfceRef0008`, `IfceRef0010`, `IfceRef0012`, `IfceRef0021`, `IfceRef0022`, `IfceRef0023`, `IfceRef0024`, `IfceRef0026`, `IfceRef0028`, `IfceRef0030`, `IfceRef0222`, `IfceRef0223`, `IfceRef0233`, `IfceRef0248`, `IfceRef0249`, `IfceRef0250`, `IfceRef0251`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
