# LegacyConfigMigrator.cs

> 源码：`InFalsusChartExt/CustomSong/Config/LegacyConfigMigrator.cs`
> SHA256：`693F9FF279954BD5015B7B2BD4960ECDA0958B386469D02DF46355E368A24379`
> 代码行数：755

## 职责与复核范围

旧曲库迁移阶段的文件、载荷及完整性检查。复核暂存、副本校验、冲突退出与重复启动，不能把部分成功当成完整迁移。

相关类型包括 LegacyConfigMigrator, PackMapping, SongMapping, LegacyMigrationOrdering。

复核入口包括 EnsureMigrated, EnsureMigratedCore, ConvertStagedPack, ConvertPackInPlace, ValidateSong, TryReadLegacyJson, WritePackJson, WriteSongIf, WritePreviewWindows, WriteLanguageArray, WriteDifficultyArray, WriteNullableDifficultyArray, WriteLevelArray, ToJsonPath, ValidateLegacyPath, FirstNonEmpty, FindPackJacket, ReadLegacyJson, WriteAtomically, ReadPackMapping, ReadSongMappings, WriteMigrationMarker, OrderByOrdinal。
