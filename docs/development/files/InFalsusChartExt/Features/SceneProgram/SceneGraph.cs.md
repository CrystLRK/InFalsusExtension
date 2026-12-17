# SceneGraph.cs

> 源码：`InFalsusChartExt/Features/SceneProgram/SceneGraph.cs`
> SHA256：`31605ABB2BFC816E46620D44B714840BF487840C74D7FFC2FE528C99F1AFF0E0`
> 代码行数：249

## 职责与复核范围

演出脚本的数据、时间与生命周期。复核事件先后、局部时间、重试与场景切换，不允许过期请求作用于新场景。

相关类型包括 SceneValueKind, SceneValue, ISceneSignalSnapshot, SceneGraph, Node。

复核入口包括 Round, Number, Boolean, Vector, FromJson, ParseType, Scalar, Floating, Compile, Evaluate, R2, Calculate, Ease。
