# CustomLibraryNativeState.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryNativeState.cs`
> SHA256：`CFA467A7AE51FB616ADEFA41744872CA1877431442C899A6A7E0EA303EEFB1D8`
> 代码行数：87

## 职责、方法和所有权

完整热重载显式引用字段写入清单。Capture按实际对象class/字段名读取metadata，拒绝缺字段与值类型字段，保存Il2CppObjectBase owner和每个原引用的Il2CppSystem.Object强根，不用裸地址代替所有权。重复捕获同对象字段拒绝。Original只返回已捕获原值；Write只允许已登记字段，调用il2cpp_field_set_value对引用字段做原生元数据写入，保留GC写屏障和对象根。

Restore逆序遍历整个写集，逐字段捕获错误并在所有字段尝试后AggregateException报告，不能第一个失败后留下后续新库数组。此类不捕获值字段、容器内部改动、Unity材质或存档IO；调用者必须在修改前对名单完整捕获，替换列表/数组而非原地改原容器，并另外处理高分updateId和导航值。字段来源为当前dump和热重载核验附录；没有全局Hook或原版逻辑修改。

## 性能、验证和回退

仅手动事务少量metadata查找与引用快照，内存按字段数有界，无每帧扫描。通用性按对象/字段与事务所有者，拒绝未登记写入；共享入口其它异常不得阻断余下恢复。测试映射T07/T10/U03及每发布点故障，当前仅源码待编译/真实IL2CPP验证，未接生产。完整回退901daede/before ZIP/bundle；没有实际游戏或存档写入。

## 2026-11-30 字段写入合同补强

Capture额外拒绝静态字段；Write验证候选对象class可赋给字段类型，原生写入后立即回读同一引用核对。失败保持由外层完整Restore处理，不把错类型指针写入字段。

完整自查增加候选准备期间变更门禁：native reference写集在退役前/发布前校验原owner；DLC可用表、导航、highscores原字典版本也核同实例原位修改，拒绝覆盖最新官方状态。字典ReadEntries同时核首末Count/version；导航副本EstimatedBytes、实际四文字行数及授权表条目计入联合账本，再交给成绩预留，不再分别漏算并存副本。退役标志区分准备失败与已销毁旧运行纹理的恢复。T10/T13/T14/T15追加版本变化/联合超额。

恢复授权保护：NativeState.Restore允许明确排除_gYA，先从实际当前授权表保留所有非本Mod拥有的最新行，再恢复旧custom派生行；用同一已存在AOT字典，不重跑DLC初始化。任何准备/恢复布局或预算失败都报告需重启，不盲写旧官方授权。旧运行资源退役若中途失败记录失败，不把仅重注册封面当完整恢复。T13增加退役失败/加载期间官方授权变化。
