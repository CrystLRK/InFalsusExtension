# CustomLibraryValidation.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/CustomLibraryValidation.cs`
> SHA256：`4FDAE8F7F7D8ABF5F7A29DB2F8345E87C76D482CC5634DB1CCAA2780DED33F35`
> 代码行数：148

## 1.0.0 SCN mode 6

按已有输入 SHA 和配置 SHA 编译单难度，将编译结果的 AnomalyOnlyScreen 传同一代同一难度蓝图。冷启动、准备热重载共用该入口；损坏或混用沿现有逐难度拒绝阶段，保留同歌正常槽位。

## 职责、方法与数据流

Compile新增默认空accountLibrary参数：逐难度开始前报告已累积缓存，完整接受blueprint前报告next；均位于坏难度局部catch之外，预算失败为整库失败。只有新完整镜像准备任务提供该回调；普通启动默认行为不改。冻结/载荷/判定/原生结构算法保持。

## 所有权、性能与回退

只影响显式手动重载准备；不改普通原版/作者文件、不写实际缓存或部署。通用性覆盖空库/重复/取消及迟到任务；有界worker、原生probe和双代账本，无逐帧全库扫描。测试映射A.T01—T16/U01—U06，当前仅实现待验证。完整回退901daede及backups/unified_hotreload_skynote_linkplay_20261129/before源码ZIP/bundle；README/Converter不改。

## 2026-12-14 本轮变更与验证

在冻结图上检查零覆盖计分键并传入蓝图。仅验证曲库时扫描一次，按难度隔离。测试混合谱。
