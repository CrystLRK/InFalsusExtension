# LegacyMigrationPayload.cs

> 源码：`InFalsusChartExt/CustomSong/Config/LegacyMigrationPayload.cs`
> SHA256：`568E80FE289A8A51076441CACAB083A5787E20A6D123C96BFF57D37CBA599AF1`
> 代码行数：86

## 职责与复核范围

旧曲库迁移阶段的文件、载荷及完整性检查。复核暂存、副本校验、冲突退出与重复启动，不能把部分成功当成完整迁移。

相关类型包括 LegacyMigrationPayload。

复核入口包括 Validate, DecodeSam, TrimToStructuralLength, IsPlausible, ReadUInt32。
