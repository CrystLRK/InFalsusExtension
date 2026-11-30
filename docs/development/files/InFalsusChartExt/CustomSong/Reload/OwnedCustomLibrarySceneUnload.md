# OwnedCustomLibrarySceneUnload.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/OwnedCustomLibrarySceneUnload.cs`
> SHA256：`6C8B1B8463FF8F641014B0B9627A2805137FC7D4D1ACABDF47FFBA7F8E3FBA2A`
> 代码行数：119

## 职责与生命周期

完整复制注册场景卸载的准入/调度/登记/完成清理。状态Prepared/DispatchAttempted/Pending/Succeeded/Failed/Unresolved；构造失败不等价提交，未知原生派发及owner变更拒绝盲恢复。独立Addressables.UnloadSceneAsync(scene,false)保留本次operation，终态按原_sdA清slot→移在途→成功移注册，最后Release一次；失败保留注册及原异常，未结束不释放。所有者按manager/containers/scene handle比对，不曲名特判；常数Tick/单operation有界。依据0314原生_RdA/_sdA全文；包装器参数/返回已核。模拟失败验证及真实Unity验收待完成。

回退：214732b源码前像/backups/hotreload_scene_operations_20261130；旧版含已知重载失败，不标安全稳定。

参数独立复核：原_RdA调用0x181E71CC0三参重载，第二参数1对应UnloadAllEmbeddedSceneObjects，不能使用省略卸载选项的二参重载。当前复制体显式保留此选项，仅autoReleaseHandle=false按自有终态观察/单次归还实现所有权适配。
