# ResultsScoreCapturePatch.cs

> 源码：`InFalsusChartExt/Patches/ResultsScoreCapturePatch.cs`
> SHA256：`670BF7DFA8060BD2F45BF5D23964506C57C3EB0C7E1A74588E4EA9950BCC120C`
> 代码行数：48

复用既有结算结束观察向回放交付具体结算实例，保持原自制成绩处理。

## 2026-12-10 回放修订

原 Start 前置只认领本次回放实际结果实例，后置负责原结算标记，终结器释放写入作用域。普通结算仍供正式成绩采集和立即回放使用。
