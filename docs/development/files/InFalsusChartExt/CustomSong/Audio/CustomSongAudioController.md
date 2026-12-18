# CustomSongAudioController.cs

> 源码：`InFalsusChartExt/CustomSong/Audio/CustomSongAudioController.cs`
> SHA256：`43EDC9CAECD21637C072918E4021D0677981C2D548201E139C96DDBD285BDA2A`
> 代码行数：1238



## 2026-12-10 回放定位与 SETCOLOR

提供当前游戏替换音源与 FMOD 声道的同一所有权验证。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0067`, `IfceRef0001`, `IfceRef0002`, `IfceRef0003`, `IfceRef0010`, `IfceRef0026`, `IfceRef0027`, `IfceRef0033`, `IfceRef0034`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-18 本机临时性能诊断（仅 IFCE_LOCAL_PROBE + BEPINEX + LAYER_CANVAS，复测后撤下）

Tick 与 Replace 作用域各自累计主线程时间，嵌套扣除。不采集曲名、路径或音频，不改 FMOD 生命周期。用选曲试听变化和空闲帧做对照。
