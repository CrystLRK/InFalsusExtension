# StoryReplayNativeRoutePatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/StoryReplayNativeRoutePatch.cs`
> SHA256：`259D80961A33DD74F80DFA5A8160DCE1C0034DF8EEAD3DC354B04D37B774CD24`
> 代码行数：389

## 重演返回选曲

由当前重演请求确认返回所有权。结算、挑战页退出及游玩中退出共用已绑定的选曲加载回调。该回调调用选曲页原 _eVA，启动 _oc 协程恢复界面和输入。曲目由选曲页 Start 按保存的曲目 ID 恢复。只在已有加载回调中执行一次，复用原协程。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0154`, `IfceRef0129`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
