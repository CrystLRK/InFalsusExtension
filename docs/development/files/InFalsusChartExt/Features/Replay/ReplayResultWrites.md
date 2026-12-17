# ReplayResultWrites.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayResultWrites.cs`
> SHA256：`FD69FDD01D953F7FDDD1ACC90BB8DA3A620C0FFBDCCECD9F9FE3B75AC266E7F4`
> 代码行数：203

## 2026-12-10 回放修订

仅在已认证的原结果 Start 线程内保护当前存档的曲档最佳成绩、库存排序和添加、掉落更新及三个结果存档委托。正式成绩 out 采用提交前读取的既有成绩。以原生构建摘要、方法签名、实际 Harmony 前置和指令同时确认接入。两加载器共用 HarmonyLib.Harmony 的明确类型名。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `ReplayResultWrites`。仍检查结算和写入保护是否就绪，不改变成绩写入规则。

## 2026-12-14 启动映射

结算回调按所属类型单独映射，排序、掉落与保存身份由 Replay 节给出。原方法归属和字节验证保留。

本文件涉及的标识为 `IfceLookup0125`, `IfceLookup0126`, `IfceLookup0156`, `IfceRef0012`, `IfceRef0043`, `IfceRef0044`, `IfceRef0130`, `IfceRef0336`, `IfceRef0337`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 1.5 包内列表、界面与加载页

提交、进入原生结算时复核存档和非街机。观看前校验保护安装。仅目标结果 Start 期间核实例与三个保存回调指针，异常走原恢复。普通成绩不改。
