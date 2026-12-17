# CustomScoreRecordComparer.cs

> 源码：`InFalsusChartExt/CustomSong/Scores/CustomScoreRecordComparer.cs`
> SHA256：`8C5E002E9A2D3926B333D0EDEE5324A3A0AE7F5DEE0182E3E9535D143E4E1846`
> 代码行数：31

## 职责与复核范围

自制成绩文件数据与曲库对应关系。核损坏、重名、谱面变化及相等记录，不能将自制数据写进官谱成绩。

相关类型包括 CustomScoreRecordComparer。

复核入口包括 Equals, CountsEqual。
