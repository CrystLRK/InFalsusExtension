# CustomSongLaunchRoutes.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/CustomSongLaunchRoutes.cs`
> SHA256：`69B896B92586AD5FD4C500B5CBD76018E8EEF851FE693CC5FC4C7AF490347C6B`
> 代码行数：306

## 1.0.0 自制加载谱师

使用已有 Tick 观察自制加载层的原生阶段。启动消费失败按实际 request ID 释放谱师副本，卸载时清理。

## 职责与目标隔离

验证profile/闭合泛型/载荷布局后接入自制谱选曲、结算重玩与重开流程；普通对象委托原入口。以请求、原生实例、来源场景和库代次限制接管，保留剧情目标差异及回调生命周期。HasReloadBlocker只读检查当前请求及原生根，不取消正常游玩或改原清理流程。

新增完整热重载只读门禁：请求HasNativeOwnership包含hand-off/model/prepared，Routes.HasReloadBlocker保护非终态及仍有原生根的失败请求；Lifecycle.IsSceneCleanupPending暴露实际延迟清理状态。不主动取消正常请求/不修改原清理算法，按钮需等真实根与pending收束，不能只等三帧。无新扫描/状态改写，验证T01/T11/T12/T13。

验证：本轮双loader编译通过；真实原生调用/菜单与失败恢复待实机。回退901daede/before。
