# SceneCurve.cs

> 源码：`InFalsusChartExt/Features/SceneProgram/SceneCurve.cs`
> SHA256：`A8F23AA56630CA7C52E0E0BA39277953F954D397F97CC09511CC81986C3DEBE9`
> 代码行数：70

## 职责与复核范围

演出脚本的数据、时间与生命周期。复核事件先后、局部时间、重试与场景切换，不允许过期请求作用于新场景。

相关类型包括 SceneCurve。

复核入口包括 Evaluate, Interpolate。
