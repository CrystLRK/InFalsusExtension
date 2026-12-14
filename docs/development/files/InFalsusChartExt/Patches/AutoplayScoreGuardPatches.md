# AutoplayScoreGuardPatches.cs

> 源码：`InFalsusChartExt/Patches/AutoplayScoreGuardPatches.cs`
> SHA256：`B591356FF771A9519B97F4896EF7A66443900ADC336E192194EDFD241B4700A2`
> 代码行数：60

## 2026-12-10 回放修订

原保存入口仅拦作用域匹配当前存档且委托 MethodInfo 属于三个原结果保存回调的请求。原 CoreScene 保存继续透传。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0012`, `IfceRef0043`, `IfceRef0195`, `IfceRef0383`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
