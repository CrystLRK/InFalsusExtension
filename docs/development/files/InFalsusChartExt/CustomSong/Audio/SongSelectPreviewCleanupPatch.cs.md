# SongSelectPreviewCleanupPatch.cs

> 源码：`InFalsusChartExt/CustomSong/Audio/SongSelectPreviewCleanupPatch.cs`
> SHA256：`FBC17752D78ABB8F8E96F749374E3A8009ADBD4CE6E11F396D37B7957E0E73EC`
> 代码行数：40

## 职责与复核范围

选曲退出时收束自制预览。核连续切歌和停播，不能释放其它来源音频。

相关类型包括 SongSelectPreviewCleanupPatch。

复核入口包括 Prepare, TargetMethod, Postfix。
