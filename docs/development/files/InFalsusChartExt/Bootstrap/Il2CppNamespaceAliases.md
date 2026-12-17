# Il2CppNamespaceAliases.cs

> 源码：`InFalsusChartExt/Bootstrap/Il2CppNamespaceAliases.cs`
> SHA256：`46EE39BAAE53D718BFEC81B207CABD12E658D6A1D60F9D71CA7CC592705AB199`
> 代码行数：31

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0002`, `IfceRef0003`, `IfceRef0004`, `IfceRef0005`, `IfceRef0006`, `IfceRef0007`, `IfceRef0008`, `IfceRef0009`, `IfceRef0010`, `IfceRef0011`, `IfceRef0012`, `IfceRef0013`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

构建时独立展开两套命名表。BepInEx 传入 LayerCanvasInteropDir 后以新包装程序集额外编译 IFCE.LayerCanvas。仅编译选中的条件分支，运行时仍严格校验实际引用和输入重写。
