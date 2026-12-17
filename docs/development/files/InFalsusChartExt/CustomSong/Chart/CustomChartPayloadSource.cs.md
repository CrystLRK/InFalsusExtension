# CustomChartPayloadSource.cs

> 源码：`InFalsusChartExt/CustomSong/Chart/CustomChartPayloadSource.cs`
> SHA256：`242A59DD809C4FEBFB0F175FAB5C57A07A03211560B17A6766610C936B8E4BD8`
> 代码行数：149

## 职责与复核范围

启动验证与进入谱面之间的独立准备数据。核预算、失效代次、未通过的档及失败清理，准备阶段不得提前发布到当前游玩状态。

相关类型包括 CustomChartPayload, CustomChartPayloadSource。

复核入口包括 GetOrLoad, Clear, Dispose, DecodeSam, TrimToStructuralLength, IsPlausible, ReadUInt32。
