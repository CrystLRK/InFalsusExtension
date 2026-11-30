# CustomLibraryStartupJob.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryStartupJob.cs`
> SHA256：`844ACC1DEAF9344509ED8505BA668BF4D6C28A8C8506DBE88EA8669AFE08F94E`
> 代码行数：91

## 职责、入口与状态

启动时尝试建立完整编码媒体镜像并从同代镜像校验/冻结；成功GetCompleted返回库，ClaimGeneration单次把镜像所有者交给CustomSongRuntime。缓存IO/权限/不支持异常时只记录一次必要英文失败日志，并退回原CustomStartupValidationJob继续正常启动，结果没有完整恢复能力，整会话热重载不可用；不会假装旧媒体可恢复。取消及原生probe失败不当缓存IO后无限重试。

Tick只有一个snapshot或fallback任务；结果或failure即终态，ExceptionDispatchInfo保留原错误。Dispose取消在途任务；未领取结果完整退役，已领取结果保持交付。路径固定PluginEnvironment.SharedDataDirectory/cache/library，位于正式Charts扫描之外。没有修改作者文件、语法、迁移或原版流程。

## 所有权、性能、验证与回退

初始代按完整输入生成路径供音频、封面、背景和边车消费；会话未成功安装前仍由runtime的_initialGeneration持有。仅首次建立有界流式IO/编译任务；失败退回原检查，不并行两个编译worker。测试映射T01/T07/T10/T13/T15，当前实现待验证、不宣称实机通过。原901daede与before源码ZIP/bundle完整回退，未部署/写实际缓存/启动游戏。

## 2026-11-30 缓存跨启动回收与失败反馈

仅初始准备启用跨启动回收。每轮构造清空ReloadUnavailableReason；普通启动降级时保存中文具体缓存/权限/空间失败原因，ASCII日志保持；ClaimGeneration和CanRestore不放宽。

测试映射：启动回收一次与异常降级/具体提示；实际文件系统及跨进程测试，Unity实机待用户。回退6d80c40/01B279C9及hotreload_cache_recovery_20261130。
