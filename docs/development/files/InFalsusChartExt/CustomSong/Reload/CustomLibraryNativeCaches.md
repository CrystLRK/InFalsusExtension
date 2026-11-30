# CustomLibraryNativeCaches.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryNativeCaches.cs`
> SHA256：`B1A855097FD3CC33A7804F7EC78B01574F0EA305CBDC0F6C55C5EBC4A818D45D`
> 代码行数：81

## 完整独立缓存构造

完整复制当前SongData._yOA与PackData._SkA新容器分支：封面SongId/ChartId到大/小AssetReference元组、BaseName到SongId、有效歌曲过滤bitmap和数组、Song到Pack关系。已核当前Steam0314、IDA infalsus107，原native全文在custom_library_hotreload_20261129/native；literal RVA0x31891C8值tutorial，原调用StartsWith(string)，不能臆造成空白检测。

只构造自有字典/数组，不改原五缓存或DLC授权。新对象去掉原same-count/非空沿用条件；有效ID、tutorial过滤、顺序及关系覆盖规则保持。Prepare迭代器按记录/小批yield供外层2ms调度；Publish通过完整NativeState写集换五缓存/关系，失败恢复旧引用。私有元组填真实Item1/Item2；实际泛型封送/运行待验证，编译不能代替IL2CPP。

预算由外层按完整原生条目与数组保守预留，O(n)只主动准备，无新游玩帧扫。T02同数量换曲、T04空库、T13逐字段恢复与两个loader必要；完整回退901daede/before，不接普通原版缓存路径。
