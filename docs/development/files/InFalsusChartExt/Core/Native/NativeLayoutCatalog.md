# NativeLayoutCatalog.cs

> 源码：`InFalsusChartExt/Core/Native/NativeLayoutCatalog.cs`
> SHA256：`6DF3E4B2E378EB0A121BCF5E05E23D3D319E00B0692E74EA7BEC9D348F120C21`
> 代码行数：681

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0001`, `IfceLookup0002`, `IfceLookup0003`, `IfceLookup0004`, `IfceLookup0005`, `IfceLookup0006`, `IfceLookup0007`, `IfceLookup0011`, `IfceLookup0012`, `IfceLookup0013`, `IfceLookup0014`, `IfceLookup0015`, `IfceLookup0016`, `IfceLookup0017`, `IfceLookup0018`, `IfceLookup0019`, `IfceLookup0020`, `IfceLookup0021`, `IfceLookup0022`, `IfceLookup0023`, `IfceLookup0024`, `IfceLookup0025`, `IfceLookup0026`, `IfceLookup0027`, `IfceLookup0028`, `IfceLookup0029`, `IfceLookup0030`, `IfceLookup0031`, `IfceLookup0032`, `IfceLookup0033`, `IfceLookup0034`, `IfceLookup0035`, `IfceLookup0036`, `IfceLookup0037`, `IfceLookup0038`, `IfceLookup0039`, `IfceLookup0040`, `IfceLookup0041`, `IfceLookup0042`, `IfceLookup0043`, `IfceLookup0044`, `IfceLookup0045`, `IfceLookup0046`, `IfceLookup0047`, `IfceLookup0048`, `IfceLookup0049`, `IfceLookup0050`, `IfceLookup0051`, `IfceLookup0052`, `IfceLookup0053`, `IfceLookup0054`, `IfceLookup0055`, `IfceLookup0056`, `IfceLookup0057`, `IfceLookup0058`, `IfceLookup0059`, `IfceLookup0060`, `IfceLookup0061`, `IfceLookup0062`, `IfceLookup0063`, `IfceLookup0064`, `IfceLookup0065`, `IfceLookup0066`, `IfceRef0002`, `IfceRef0008`, `IfceRef0010`, `IfceRef0012`, `IfceRef0021`, `IfceRef0022`, `IfceRef0023`, `IfceRef0024`, `IfceRef0025`, `IfceRef0026`, `IfceRef0027`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 轨道池、HUD 与回放版本提示

LaunchPayloadSize 和 LaunchDifficultyOffset 随模板固定。TrackPool.Read 首次核 Track 字段、位置、包装器泛型实参和原生闭合类，之后只取当前实例并核类型。按角色独立失败且只报一次，不保留池地址。核三版字段及旧错位反例。
