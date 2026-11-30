# CustomLibraryInputSnapshot.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryInputSnapshot.cs`
> SHA256：`851603A8FDD44B48172A10413078ACF5962BDCE16C81781485041391A84BCBBA`
> 代码行数：276

## 职责、数据流与生命周期

自有整代输入镜像，保留原相对文件名与目录/ParserKey，既有资源读取器从当前plan所属不可变根读文件，不再从被作者覆盖的路径懒读。Capture只处理显式传入清单，流式复制与SHA，+64MiB事务空间/+512MiB卷余量准入；ValidateSources验证全清单字节与原缺失输入仍缺失。当前尚未接入启动/重载，不写实际游戏缓存。

初始所有者租约1，Acquire提供独立幂等租约；Dispose退役，最后租约退出才能清理。清理目标必须在自有cacheRoot下一层generation目录，逐层拒绝重解析点，绝不跟随链接递归删除。清理失败保留实际文件供代次账本处理，不自动循环重试。

## 边界与性能

仅System.IO/托管数据，无Unity/FMOD/原生表访问，不改作者文件。每次复制/验证1MiB有界缓冲，摘要/路径列表随输入数增长，综合CPU/磁盘与最多两代准入由后续代次所有者统一管理。故障/取消/源变化/链接/租约清理隔离测试待执行；不是热重载完成或实机通过。回退901daede及本轮before完整源码包。

## 2026-11-30 资源镜像元数据账本

新增MetadataBytes按镜像根/源根、每条源路径/相对路径/SHA字符串、缺失列表及对象开销保守计数，供综合CPU准入使用。复制/哈希仍1MiB流式，来源复验、租约与安全回收算法保持；不把编码文件ByteCount当驻留内存。

源缓存退役I/O改为单次后台Cleanup任务，最后租约退出才调度，不在菜单帧同步删除整库。Live强根注册表追踪未完成/失败清理，主线程CanStart拒绝未退役资料，不能因取消/Task完成就允许第三代。未拥有的现存缓存仅统计不删除，超过256MiB/10万路径/reparse拒绝新镜像；启动可按原fallback禁用本次完整重载。内存/字节账本不假定清理已完成，不自动无限重试。实际缓存/游戏本轮未写，T11/T15与异步取消收敛待检查。
