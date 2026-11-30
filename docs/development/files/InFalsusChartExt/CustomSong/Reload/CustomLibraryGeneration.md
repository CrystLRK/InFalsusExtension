# CustomLibraryGeneration.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryGeneration.cs`
> SHA256：`8D94B7FAD84A72A95B306D57E1F14E4D5A39E0E4D28B7ABAE684594DF0E22697`
> 代码行数：86

## 职责、方法与数据流

CustomLibraryGeneration持有ValidatedCustomLibrary与完整编码输入镜像；Acquire只借租约，Dispose只退役自有镜像。GenerationStore.Initialize只一次；Commit在原生及新菜单已提交后才换活动代并退役旧代。CanPrepare在旧租约/清理失败时拒绝第三代。CheckMemory把活动/候选已知冻结与元数据、256MiB临时预留、2MiB I/O和具体原生缓冲加总，512MiB超限拒绝。当前未接生产初始化/设置流程；测试需覆盖换代失败、租约、删除失败和溢出，不冒称实机。

## 所有权、性能与回退

只影响显式手动重载准备；不改普通原版/作者文件、不写实际缓存或部署。通用性覆盖空库/重复/取消及迟到任务；有界worker、原生probe和双代账本，无逐帧全库扫描。测试映射A.T01—T16/U01—U06，当前仅实现待验证。完整回退901daede及backups/unified_hotreload_skynote_linkplay_20261129/before源码ZIP/bundle；README/Converter不改。

门禁异常局部返回不可用并最多一次英文warning，不从设置刷新冒泡影响其它按钮。GenerationStore.CanPrepare在已删除退役镜像后清Retiring强根，再允许下一代，避免已回收目录但仍持有上一库冻结图导致第三代漏计。Idle不触额外I/O。
