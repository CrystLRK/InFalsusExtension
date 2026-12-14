# CustomLibraryNativeCaches.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryNativeCaches.cs`
> SHA256：`B30622D253D5171DC2697B95ECE89ED6350D6F303EBF6B123B42DE7F5DB698C3`
> 代码行数：81

## 完整独立缓存构造

完整复制当前SongData._yOA与PackData._SkA新容器分支：封面SongId/ChartId到大/小AssetReference元组、BaseName到SongId、有效歌曲过滤bitmap和数组、Song到Pack关系。已核当前Steam0314、IDA infalsus107，原native全文在custom_library_hotreload_20261129/native；literal RVA0x31891C8值tutorial，原调用StartsWith(string)，不能臆造成空白检测。

只构造自有字典/数组，不改原五缓存或DLC授权。新对象去掉原same-count/非空沿用条件；有效ID、tutorial过滤、顺序及关系覆盖规则保持。Prepare迭代器按记录/小批yield供外层2ms调度；Publish通过完整NativeState写集换五缓存/关系，失败恢复旧引用。私有元组填真实Item1/Item2；实际泛型封送/运行待验证，编译不能代替IL2CPP。

预算由外层按完整原生条目与数组保守预留，O(n)只主动准备，无新游玩帧扫。T02同数量换曲、T04空库、T13逐字段恢复与两个loader必要；完整回退901daede/before，不接普通原版缓存路径。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0063`, `IfceLookup0064`, `IfceLookup0098`, `IfceLookup0099`, `IfceLookup0100`, `IfceLookup0101`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
