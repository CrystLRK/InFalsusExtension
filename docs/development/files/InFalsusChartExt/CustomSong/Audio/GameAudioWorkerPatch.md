# GameAudioWorkerPatch.cs

> 源码：`InFalsusChartExt/CustomSong/Audio/GameAudioWorkerPatch.cs`
> SHA256：`5FD3C1CA3898D1258A3FE43D7B97CF1B20AE2ED093AF90219F62C1B6CB19563D`
> 代码行数：36

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0068`, `IfceRef0002`, `IfceRef0003`, `IfceRef0027`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
