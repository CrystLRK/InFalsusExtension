# LegacyMigrationTransaction.cs

> 源码：`InFalsusChartExt/CustomSong/Config/LegacyMigrationTransaction.cs`
> SHA256：`CEA4889284462BCAD70317CF7BA1ED8293FA2A9300D312D56A7869527CF8F955`
> 代码行数：373

## 职责与复核范围

旧曲库迁移阶段的文件、载荷及完整性检查。复核暂存、副本校验、冲突退出与重复启动，不能把部分成功当成完整迁移。

相关类型包括 LegacyMigrationReceipt, LegacyMigrationTransaction。

复核入口包括 Nested, Run, Attempt, Advance, Source, Target, Save, Require, Load, ValidatePreserved, DiscardStage。
