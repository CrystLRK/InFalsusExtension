# CustomScorePlanIndex.cs

> 源码：`InFalsusChartExt/CustomSong/Scores/CustomScorePlanIndex.cs`
> SHA256：`D07D55244AB49962F3CCC9C4AE964995FAC046E901D97E446CEF8AE2FF423C3B`
> 代码行数：86

## 职责与复核范围

自制成绩文件数据与曲库对应关系。核损坏、重名、谱面变化及相等记录，不能将自制数据写进官谱成绩。

相关类型包括 CustomScorePlanIndex。

复核入口包括 TryGetSong, TryGetSongInfo, TryGetChart, Key, DifficultyName。
