# SkyColorRuntime.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyColorRuntime.cs`
> SHA256：`A90B0ABACEA9D1943A9013274BE34D9983EB104BED6F255F8DDE17416890E420`
> 代码行数：944

## 2026-12-13 天空镜像与自动判定

原生池雷区颜色核对 NativeNoteId 和实际自有克隆地址。对象换绑或回收时只恢复仍引用该克隆的材质，防止覆盖复用对象。验证碰雷、避开、退出再进和对象复用。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0346`, `IfceRef0347`, `IfceRef0349`, `IfceRef0350`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
