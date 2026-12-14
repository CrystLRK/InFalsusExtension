# BombJudgePatch.cs

> 源码：`InFalsusChartExt/Patches/BombJudgePatch.cs`
> SHA256：`D30FD44FF43205702EF0EBDF3ACC4306BD3E94429C595A062272D55937680EEF`
> 代码行数：22

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0010`, `IfceRef0026`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
