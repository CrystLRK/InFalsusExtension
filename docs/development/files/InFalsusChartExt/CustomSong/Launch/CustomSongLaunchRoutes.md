# CustomSongLaunchRoutes.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/CustomSongLaunchRoutes.cs`
> SHA256：`6264D2FC7E5B2F54E63AF10940D2A2AEC9DCA8FBFD6021A7320BDB70A73BD1F4`
> 代码行数：389

## 1.0.0 自制加载谱师

使用已有 Tick 观察自制加载层的原生阶段。启动消费失败按实际 request ID 释放谱师副本，卸载时清理。

## 1.0.0 自制谱异象

选曲与结算再玩在创建自制请求时获取重演偏好，即时重开只继承同一已安装蓝图和当前谱代的模式。原有自制入口、交接顺序及普通歌曲路由保持。

## 职责与目标隔离

验证profile/闭合泛型/载荷布局后接入自制谱选曲、结算重玩与重开流程；普通对象委托原入口。以请求、原生实例、来源场景和库代次限制接管，保留剧情目标差异及回调生命周期。HasReloadBlocker只读检查当前请求及原生根，不取消正常游玩或改原清理流程。

新增完整热重载只读门禁：请求HasNativeOwnership包含hand-off/model/prepared，Routes.HasReloadBlocker保护非终态及仍有原生根的失败请求；Lifecycle.IsSceneCleanupPending暴露实际延迟清理状态。不主动取消正常请求/不修改原清理算法，按钮需等真实根与pending收束，不能只等三帧。无新扫描/状态改写，验证T01/T11/T12/T13。

验证：本轮双loader编译通过；真实原生调用/菜单与失败恢复待实机。回退901daede/before。

## 1.0.0 自制加载谱师

使用已有 Tick 观察自制加载层的原生阶段。启动消费失败按实际 request ID 释放谱师副本，卸载时清理。

## 1.0.0 自制谱异象片头

只在支持的自制首玩和结算续接挂一个独立视频。取得栈顶输入后，原结果分支和音效在结束、跳过或失败时一次执行。输入门禁超时、取消或所有者变化仅回收，即时重开沿已安装模式跳过片头。
