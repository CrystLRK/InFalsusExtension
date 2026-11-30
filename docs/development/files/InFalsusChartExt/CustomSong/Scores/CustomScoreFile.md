# CustomScoreFile.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Scores/CustomScoreFile.cs`
> SHA256：`BC8E32010D34B7C3C379A4A6854DADC9C38D5F355F9EA6BDF64D4BCE625E90B1`
> 代码行数：283

CustomScoreFile负责自制谱独立JSON成绩持久化，Gate串行，Load验证主文件/备份、保留损坏副本并恢复备份；Save校验文档、UTF8临时文件、备份与原子替换。Key用长度前缀避免分隔符碰撞。ResolvePath由PluginEnvironment数据目录定位；不写原版存档。

ReadForReload为新增手动重载只读入口，只验证主文件并返回SHA256，不修复、建空文件或替换坏文件；SaveForReload在菜单就绪提交前核同一摘要，再沿已有Save。损坏/变化拒绝目标事务；普通Load/Save保持。文件副本需计入外层预算，32MiB上限，非逐帧I/O。T13/T14要求坏文件/外部变化/写失败保持原库。真实事务待接；回退901daede/before。

空旧库且主/备份均不存在时，目标只读准备可返回空文档与MISSING身份；不在准备期创建文件，提交仍检查未被外部写入。非空旧库缺文件/仅有备份/坏文件继续拒绝，不静默修复或覆盖。覆盖T04空库→有库。

故障自查：成绩按实际文件长度8倍+实际原生条目计入联合分配预留，不再固定96MiB；每次只读/提交都限制在已批准长度，外部变大在分配前拒绝。菜单请求即使尚未取得有效handle，已提交未收束也拒绝盲恢复二次加载；成功/失败回调明确loadFinished，根缺失场景仍按实际handle退役。真实原生/Unity待验。
