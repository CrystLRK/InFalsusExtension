# CustomChartLaunchRequest.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/CustomChartLaunchRequest.cs`
> SHA256：`4783A8226759DE6E69A5D82BF0FD197E1A65056C35F526A5527988EFEEDC6F98`
> 代码行数：121

## 职责与状态

每局自制谱请求绑定库代次、源组件实例和真实scene身份，实例化冻结蓝图/独立原生模型；Confirm/Submit/Install/Complete/Cancel/Fail约束交接与释放，回调根有24项上限。HasNativeOwnership为热重载提供只读拒绝条件，不能仅凭Failed终态推断原生交接已退出。

新增完整热重载只读门禁：请求HasNativeOwnership包含hand-off/model/prepared，Routes.HasReloadBlocker保护非终态及仍有原生根的失败请求；Lifecycle.IsSceneCleanupPending暴露实际延迟清理状态。不主动取消正常请求/不修改原清理算法，按钮需等真实根与pending收束，不能只等三帧。无新扫描/状态改写，验证T01/T11/T12/T13。

验证：本轮双loader编译通过；真实原生调用/菜单与失败恢复待实机。回退901daede/before。
