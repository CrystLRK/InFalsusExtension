# TimingGroupNativeFlickRuntime.cs

> 源码：`InFalsusChartExt/Features/TimingGroups/TimingGroupNativeFlickRuntime.cs`
> SHA256：`163EE724F90AA7A3781EC125BC51EBC2AD335C6CBF5EF8CDC95338198D3F5135`
> 代码行数：102

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0008`, `IfceRef0030`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
