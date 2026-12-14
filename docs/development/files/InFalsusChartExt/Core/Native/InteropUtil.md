# InteropUtil.cs

> 源码：`InFalsusChartExt/Core/Native/InteropUtil.cs`
> SHA256：`E28B07B0F477A4D4B75993C8855DCF38FF53BF2A33E0C27DF487A5121A2D4245`
> 代码行数：88

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0005`, `IfceLookup0006`, `IfceLookup0007`, `IfceLookup0008`, `IfceLookup0009`, `IfceLookup0010`, `IfceRef0012`, `IfceRef0021`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
