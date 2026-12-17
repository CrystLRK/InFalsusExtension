# SceneTimeline.cs

> 源码：`InFalsusChartExt/Features/SceneProgram/SceneTimeline.cs`
> SHA256：`DA856E8B19F7C2C221C207A60FE97FAABBF9B40D044229045ECBA62C6077093E`
> 代码行数：221

## 职责与复核范围

演出脚本的数据、时间与生命周期。复核事件先后、局部时间、重试与场景切换，不允许过期请求作用于新场景。

相关类型包括 ISceneActionExecutor, SceneRecordKey, SceneTimeline, Rule, Pending, ClockSnapshot。

复核入口包括 Equals, GetHashCode, TryRead, AdvanceFixed, EvaluateRules, AcceptRealRecordEvent, Schedule, FlushRuleActions, RequiresReady, Execute, Clear。
