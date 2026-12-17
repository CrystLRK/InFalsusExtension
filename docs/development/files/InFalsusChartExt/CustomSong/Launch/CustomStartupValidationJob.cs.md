# CustomStartupValidationJob.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/CustomStartupValidationJob.cs`
> SHA256：`A2E97396676038CFDCE09FB598DDB003601F6DE7E4620C152518C354D5ED88F3`
> 代码行数：76

## 职责与复核范围

启动验证与进入谱面之间的独立准备数据。核预算、失效代次、未通过的档及失败清理，准备阶段不得提前发布到当前游玩状态。

相关类型包括 CustomStartupValidationJob, Probe。

复核入口包括 Tick, GetCompleted, Dispose, ObserveFailure。
