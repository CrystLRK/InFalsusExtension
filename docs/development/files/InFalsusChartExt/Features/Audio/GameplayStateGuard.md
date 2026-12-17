# GameplayStateGuard.cs

> 源码：`InFalsusChartExt/Features/Audio/GameplayStateGuard.cs`
> SHA256：`A85964AEE7F69DC3988AD0ED6A62A7AEC7D2B41634459757F3020E7127387580`
> 代码行数：204

## 2026-12-14 谱尾保护 · 本轮变更与验证

Tick 核对扩展谱、编译代次和玩家身份后，按本局 JudgmentTail 准备窗口。SCREEN 和音频的既有延长规则保留，自动输入列表不再决定谱尾。身份失配或编译未完成时不写。重试或更换判定器时重新准备。离线验证第四档超时补数门限为 13 秒，覆盖空池、重试、仅界外键和密度尾点。实机待验。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `GameplayStateGuard`。保留 NativeRead、AudioOffset、布局和编译代次检查，不改谱尾时间。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0106`, `IfceLookup0107`, `IfceLookup0108`, `IfceLookup0109`, `IfceRef0001`, `IfceRef0010`, `IfceRef0026`, `IfceRef0028`, `IfceRef0084`, `IfceRef0224`, `IfceRef0225`, `IfceRef0226`, `IfceRef0227`, `IfceRef0228`, `IfceRef0229`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

按新包装器映射判定时钟，读取秒值并保留调用方的毫秒换算，原有状态和退出清理不变。
