# LegacyMigrationFiles.cs

> 源码：`InFalsusChartExt/CustomSong/Config/LegacyMigrationFiles.cs`
> SHA256：`2B32F7C6808AC2ECEE0B93160F9EA492EEC88883CA71FBBFE6AA7E456684E565`
> 代码行数：191

## 职责与复核范围

旧曲库迁移阶段的文件、载荷及完整性检查。复核暂存、副本校验、冲突退出与重复启动，不能把部分成功当成完整迁移。

相关类型包括 LegacyMigrationSnapshot, LegacyMigrationFile, LegacyMigrationFiles。

复核入口包括 Capture, Validate, Same, Contains, CopyTo, DeleteRemaining, Read, CheckRelative, Child, CheckPath, Save。
