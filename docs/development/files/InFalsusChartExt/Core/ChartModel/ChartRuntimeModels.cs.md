# ChartRuntimeModels.cs

> 源码：`InFalsusChartExt/Core/ChartModel/ChartRuntimeModels.cs`
> SHA256：`170E67A0078DFA56A82316406F6106CDA6FD0EFA057E51C838534FC024779929`
> 代码行数：91

## 职责与复核范围

处理谱面容器、运行记录或视觉描述。按本次谱面生成数据，复核空记录、分数及编解码边界，切谱不得复用上次记录。

相关类型包括 VisualChart, NativeChart, ChartRuntimeRules。

复核入口包括 Add, Clear。
