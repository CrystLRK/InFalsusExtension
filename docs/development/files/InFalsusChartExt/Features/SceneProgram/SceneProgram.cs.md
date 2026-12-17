# SceneProgram.cs

> 源码：`InFalsusChartExt/Features/SceneProgram/SceneProgram.cs`
> SHA256：`3DFBBA894EE88D77F2EFE9EC9B973CFDBC0CEEFC7E3E1EC1F11614FF1F37443D`
> 代码行数：266

## 职责与复核范围

演出脚本的数据、时间与生命周期。复核事件先后、局部时间、重试与场景切换，不允许过期请求作用于新场景。

相关类型包括 SceneProgram, SceneAction, SceneJson。

复核入口包括 IsMarker, Load, Text, Number, Error, Require, Id, Integer, MarkerTime, Fields, ValidateTree, HashBytes, Hash, CompareCodepoints, Quote, Canonical。
