# SceneLifetime.cs

> 源码：`InFalsusChartExt/Features/SceneProgram/SceneLifetime.cs`
> SHA256：`EABE41E78BCB154C6597B5543CEAA1FE64ADABF030EADD50B27C900D0BC699F6`
> 代码行数：66

## 职责与复核范围

演出脚本的数据、时间与生命周期。复核事件先后、局部时间、重试与场景切换，不允许过期请求作用于新场景。

相关类型包括 SceneOwner, SceneLifetime, SceneClock。

复核入口包括 Equals, GetHashCode, Matches, Invalidate, Observe, Reset。
