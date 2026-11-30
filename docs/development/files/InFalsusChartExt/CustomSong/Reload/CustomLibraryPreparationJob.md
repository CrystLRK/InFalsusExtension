# CustomLibraryPreparationJob.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryPreparationJob.cs`
> SHA256：`CFCA18EB5A68CC8FA6F87C9846169120B2302704CA7C0AF4FA3FE5A3128370B0`
> 代码行数：131

## 职责、方法与数据流

一个worker先按正式引用清单创建只读镜像，再从镜像根发现/编译/冻结；ParserKey/相对文件名保持。编译前与逐库累积调用综合账本，每个主线程原生probe计算128字节note/32字节event和头部；全部验证完成再复查原始来源字节和目录集合。Tick完整复制既有原生probe阶段；仅worker等待Completion，主线程按Advance有界推进。TakeCompleted明确转移一次所有权；取消/Dispose撤销probe并用终结continuation释放晚到未领取代次，不阻塞Unity。尚未接按钮/初始代，组合及故障检查待做。

## 所有权、性能与回退

只影响显式手动重载准备；不改普通原版/作者文件、不写实际缓存或部署。通用性覆盖空库/重复/取消及迟到任务；有界worker、原生probe和双代账本，无逐帧全库扫描。测试映射A.T01—T16/U01—U06，当前仅实现待验证。完整回退901daede及backups/unified_hotreload_skynote_linkplay_20261129/before源码ZIP/bundle；README/Converter不改。

取消任务暴露IsDisposalComplete，协调器在晚到释放续接完成前拒绝新准备，防第三代。菜单每个卸载/加载回调捕获单调operation generation，旧回调不能覆盖恢复轮；即使新场景根组件缺失也先保存实际SceneInstance供卸载，设置关闭同时等待gameplayPanel的输入释放。T11/T12/T13追加这些负例。
