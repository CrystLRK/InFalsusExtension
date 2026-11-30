# OwnedCustomLibrarySceneLoad.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/OwnedCustomLibrarySceneLoad.cs`
> SHA256：`5BE7A52E9EA4ED4349EA108B8E133092AE006CB6097300FAD4A613DA354F0E7A`
> 代码行数：142

## 职责与生命周期

原生_yE/_SdA加载保留，唯一差异为经_TdA完整证实允许为空的可选_MPA；不构造SceneInstance/AsyncOperationHandle非blittable回调。Advance同时等待真实operation成功、原请求清理、在途移除、注册同一scene，再返回目标；Result提前保存供恢复处理根缺失。请求pointer/manager/container/operation身份防晚到串代，无固定延时判就绪，不释放原生加载器所有的load handle。常数Tick，普通原生加载不Hook；实际加载/失败/恢复仍待验。

回退：214732b源码前像/backups/hotreload_scene_operations_20261130；旧版含已知重载失败，不标安全稳定。

终态自查补齐：原生_tdA失败先清_HPA却保留_hPA/_iPA，不能重试时直接忽略，也不能累积失败引用。只在请求为空、目标未注册、同一新operation确认为Failed/IsDone时接收原生已放弃的失败引用，metadata清自己的_iPA/在途，再Release一次；成功加载引用不动。同步_tdA抛错也按新旧operation身份核对，未知提交仍Unresolved；清理错误与原始异常聚合。
