# SceneGrammar.cs

> 源码：`InFalsusChartExt/Features/SceneProgram/SceneGrammar.cs`
> SHA256：`B890BA057B89684BC2A3C9E8315609E5EA0C78F823D28092ADCF82304DB89241`
> 代码行数：239

## 职责与复核范围

演出脚本的数据、时间与生命周期。复核事件先后、局部时间、重试与场景切换，不允许过期请求作用于新场景。

相关类型包括 SceneGrammar。

复核入口包括 Lookup, OneOf, Arg, Flag, ValidateAction, ValidateDefinitions。
