# LegacyMigrationValidation.cs

> 源码：`InFalsusChartExt/CustomSong/Config/LegacyMigrationValidation.cs`
> SHA256：`E63F8BB0DCBD6B45828706FBDF7759FC571041755BEE86B8286BC31CCA7A1C07`
> 代码行数：175

## 职责与复核范围

旧曲库迁移阶段的文件、载荷及完整性检查。复核暂存、副本校验、冲突退出与重复启动，不能把部分成功当成完整迁移。

相关类型包括 LegacyMigrationValidation。

复核入口包括 Convert, ValidateOutput, Read, CheckProperties, Slot, Optional, First, Resolve, Equal, Faces。
