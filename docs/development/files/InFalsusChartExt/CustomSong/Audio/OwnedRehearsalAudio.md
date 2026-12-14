# OwnedRehearsalAudio.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Audio/OwnedRehearsalAudio.cs`
> SHA256：`98228A71A843FEAECDBC30A8407324712538FDFCAF12E60BF2ABE17B433F7B7A`
> 代码行数：176

自制重演请求并行持有当前片头的音轨准备结果。后台持快照租约，主线程读取游戏 FMOD System 与片头音量组并创建独立音轨。首帧以视频时间定位起播，退出及跳过先停 Channel 再释放 Sound。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0067`, `IfceLookup0069`, `IfceLookup0070`, `IfceRef0002`, `IfceRef0033`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
