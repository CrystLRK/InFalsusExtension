# CustomScoreFileValidator.cs

> 源码：`InFalsusChartExt/CustomSong/Scores/CustomScoreFileValidator.cs`
> SHA256：`E5A3FB81438418C26259BF21236317304A16BB128D36EA43C3280D125457DB32`
> 代码行数：136

## 职责与复核范围

自制成绩文件数据与曲库对应关系。核损坏、重名、谱面变化及相等记录，不能将自制数据写进官谱成绩。

相关类型包括 CustomScoreFileValidator。

复核入口包括 Validate, ValidateEntry, ValidateCounts, IsDifficulty。
