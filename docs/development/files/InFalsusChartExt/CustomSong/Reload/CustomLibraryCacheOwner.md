# CustomLibraryCacheOwner.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryCacheOwner.cs`
> SHA256：`8BD0A3EDD66988AED2547DE85CC41AA75C0F12FDD0443D2A2422104B54576F02`
> 代码行数：292

## 职责、所有权与调用边界

独立托管文件系统缓存所有者，管理新generation目录的格式标记与缓存根旁置持续独占读写锁。标记记录固定Magic、规范缓存根、generation GUID和随机owner GUID，不使用PID存活推断。FileShare.Delete允许持锁改名，但不允许另一个读写所有者同时打开；所有资源写入前Create/Flush(true)，到全部租约释放并清理后才Dispose。进程终止由系统释放锁，便于下次启动确认过期。

Reclaim只在启动工作线程调用一次，100000路径预算及取消检查，验证直接子目录、marker一致性、全部路径/祖先无重解析点后锁内改名到.retired-generation，再逐文件和后序目录删除。marker最后删除，删空目录后删除根旁锁，关闭句柄完成Windows delete-pending。中断后的隔离目录仍可认领；未知/无标记/占用/无权限保留，计入原残留预算。ReclaimResult区分Removed/Busy/Unknown/Failed；ReclaimException保存ASCII错误与中文用户原因，不依赖Unity或原版。

## 性能、测试与回退

无逐帧/退出整库等待；启动一次有界IO，标记16KiB上限，租约内存沿原generation持有。新增文件系统操作须用实际Windows独立进程核FileShare.Delete持锁改名、强退释放、占用/取消/路径与预算，模拟不代表Unity生命周期。生产快照/启动集成待后续步骤；完整前像6d80c40/01B279C9及backups/hotreload_cache_recovery_20261130。

## 真实Windows修订

实际5项文件系统检查已证明：目录内部持锁即使FileShare.Delete也会使目录改名Access denied，旧形态不可交付。现旁置.ifce-lock-generation-GUID持续锁，目录内.ifce-owner-v1与锁内容完全一致才允许回收；锁不随目录移动，真实持锁改名/marker最后删除/孤代回收5项通过。额外回收目录已消失而留下的有效同身份旁锁；不删除未知/无标记目录。正在补完整跨进程与故障测试，不冒称游戏验收通过。

独立自查补齐：Create拒绝既存代目录，内部marker采用CreateNew和Flush(true)，避免覆盖未知同名目录并确保资源写前身份落盘。实际junction两检查通过；跨进程49和启动53项记录在候选目录。
