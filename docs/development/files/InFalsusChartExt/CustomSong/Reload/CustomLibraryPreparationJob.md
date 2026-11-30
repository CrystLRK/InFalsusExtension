# CustomLibraryPreparationJob.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryPreparationJob.cs`
> SHA256：`7D4DD786438C70B081D7D2ADA1EE541A86C978056E97C0FBB4E36B74BFABDC05`
> 代码行数：144

## 职责、方法与数据流

一个worker先按正式引用清单创建只读镜像，再从镜像根发现/编译/冻结；ParserKey/相对文件名保持。编译前与逐库累积调用综合账本，每个主线程原生probe计算128字节note/32字节event和头部；全部验证完成再复查原始来源字节和目录集合。Tick完整复制既有原生probe阶段；仅worker等待Completion，主线程按Advance有界推进。TakeCompleted明确转移一次所有权；取消/Dispose撤销probe并用终结continuation释放晚到未领取代次，不阻塞Unity。尚未接按钮/初始代，组合及故障检查待做。

## 所有权、性能与回退

只影响显式手动重载准备；不改普通原版/作者文件、不写实际缓存或部署。通用性覆盖空库/重复/取消及迟到任务；有界worker、原生probe和双代账本，无逐帧全库扫描。测试映射A.T01—T16/U01—U06，当前仅实现待验证。完整回退901daede及backups/unified_hotreload_skynote_linkplay_20261129/before源码ZIP/bundle；README/Converter不改。

取消任务暴露IsDisposalComplete，协调器在晚到释放续接完成前拒绝新准备，防第三代。菜单每个卸载/加载回调捕获单调operation generation，旧回调不能覆盖恢复轮；即使新场景根组件缺失也先保存实际SceneInstance供卸载，设置关闭同时等待gameplayPanel的输入释放。T11/T12/T13追加这些负例。

## 2026-11-30 缓存跨启动回收与失败反馈

新增默认false的recoverPreviousSession，仅StartupJob显式true；工作线程在收集输入前一次有界Reclaim并输出ASCII汇总，当前手动重载不再次扫描回收。残留阻断Capture时保留原异常并提供锁占用/未知归属/失败具体分类；路径拒绝转缓存失败，不让启动误标可恢复。校验/原生探针/取消/预算保持。

测试映射：启动回收一次与异常降级/具体提示；实际文件系统及跨进程测试，Unity实机待用户。回退6d80c40/01B279C9及hotreload_cache_recovery_20261130。
