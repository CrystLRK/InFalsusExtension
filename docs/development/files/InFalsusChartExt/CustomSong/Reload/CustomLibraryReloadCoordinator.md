# CustomLibraryReloadCoordinator.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryReloadCoordinator.cs`
> SHA256：`08F65A0612A9DEB9CF9BDC0634630E36AE475D1768EDF035F5357746491415F2`
> 代码行数：342

## 单请求事务

维护Idle/Preparing/NativeCandidate/PublishCandidate/Leaving/Recovering/RestartRequired。CanStart从实际输入backing数组head向下确认设置来源，只允许Hub/SongSelect；保护初始完整可恢复代、旧租约、全局切换、Track/启动原生根与剧情请求。Start创建一个worker，Tick逐步接整代冻结/有界原生候选/完整发布快照；准备期间来源/设置改变取消，不排队。

菜单复制体回调PublishAfterUnload须请求ID/活动代匹配，真实源卸载/延迟清理收束后停自有音频、退役旧运行资源，越过Unity延迟Destroy帧边界才发布。菜单输入就绪后Commit持久化成绩/换活动代；失败只尝试一次完整恢复，恢复再失败保留恢复资料与输入锁，明确需重启，不循环销毁/加载。Cancel仅Preparing三阶段；请求终态英文ASCII日志，中文界面提示限时，必要失败保留。

ReleaseCandidate按所有权分别退役未发布候选，不能销毁已经进Store的活动代；Dispose同边界。正常游玩只有Idle分支常量返回，不做文件扫描/哈希，不变谱面语义。单线程/512MiB综合账本/最多两代/2ms目标保留；原生大动作不可拆，不许诺零卡顿。

## 验证与回退

T01–T16及U组合要求真实输入/handle、坏难度/空库、同路径资源更新、每个写点和菜单失败恢复、旧租约/预算/取消/双加载器；目前新源码待构建/自查，尚未接设置按钮或部署。原始完整定稿与附录为算法/所有权依据，不通过名字猜ready。回退901daede/before/resume_20261130，不修改Converter/源谱/存档/正式游戏，不远程/启动游戏。

取消任务暴露IsDisposalComplete，协调器在晚到释放续接完成前拒绝新准备，防第三代。菜单每个卸载/加载回调捕获单调operation generation，旧回调不能覆盖恢复轮；即使新场景根组件缺失也先保存实际SceneInstance供卸载，设置关闭同时等待gameplayPanel的输入释放。T11/T12/T13追加这些负例。

源缓存退役I/O改为单次后台Cleanup任务，最后租约退出才调度，不在菜单帧同步删除整库。Live强根注册表追踪未完成/失败清理，主线程CanStart拒绝未退役资料，不能因取消/Task完成就允许第三代。未拥有的现存缓存仅统计不删除，超过256MiB/10万路径/reparse拒绝新镜像；启动可按原fallback禁用本次完整重载。内存/字节账本不假定清理已完成，不自动无限重试。实际缓存/游戏本轮未写，T11/T15与异步取消收敛待检查。

门禁异常局部返回不可用并最多一次英文warning，不从设置刷新冒泡影响其它按钮。GenerationStore.CanPrepare在已删除退役镜像后清Retiring强根，再允许下一代，避免已回收目录但仍持有上一库冻结图导致第三代漏计。Idle不触额外I/O。

必要失败日志修订：进入恢复前即记录request/事务phase/菜单Stage及首次完整异常；恢复再失败同时保留原异常和恢复异常，消除仅看到二次门禁的证据缺失。没有新周期/采样日志，普通成功路径不增诊断。统一日志出口ASCII合同保持。

## 2026-11-30 缓存跨启动回收与失败反馈

准入仍检查Installed/OfficialBaseline/Generations.CanPrepare；不能准备时优先显示StartupJob记录的具体缓存原因，未改变源菜单/场景/恢复状态或成功条件，不吞错误。

测试映射：启动回收一次与异常降级/具体提示；实际文件系统及跨进程测试，Unity实机待用户。回退6d80c40/01B279C9及hotreload_cache_recovery_20261130。

## 2026-11-30 成功原位反馈

仅成功commit后写Status并清旧浮窗/_showUntil，设置原区域继续显示结果；恢复失败/已恢复仍Report，RestartRequired保持。无计时器/分配新增，原事务与算法不变；测试区分成功无GUI.Box与失败保留。

## 2026-11-30 本轮变更

入口/准备每次推进与离开前只读复核LinkPlay；仅稳定等待房间开放Title来源，普通标题仍拒绝。三来源DataAccess统一只读取，传入离开前准入回调，成功Status保留/无浮窗，过渡提示对应Hub。发布/坏难度/恢复/成绩算法不变，夹具与原生互操作待验证，非游玩帧执行有限状态读取。

## 2026-11-30 本轮变更

交付前按仓库文本合同规范化换行并重新绑定源码SHA/行数，逻辑不变；此前各项结论保留，待最终构建与冻结输入核对。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0084`, `IfceRef0184`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

新版入口和标题页已改变，旧菜单重载不再受理，重启时仍由自制曲库初始化接入。

## 2026-12-17 曲目列表、场景身份与失败提示

场景身份按模板统一为 SceneKey。LayerCanvas 读取 SceneHandle.m_Value.m_rawData 全部 64 位，旧版保留 int。创建时记录、使用时比对、退出按所属场景释放，实例 ID 保持独立。字段读取无额外分配。测试覆盖进谱、重试和选曲重进，关闭的界面只核编译与身份传递。

## 2026-12-17 1.5 包内列表、界面与加载页

按设置页面、来源场景全宽键及原代次接收重载。准备可取消，关页等待有效输入后才转场。按 1.5 的提示、模态与三角过渡交接，失败保留旧库或走既有恢复。检查 LinkPlay、重试与失败提示。

## 2026-12-18 MelonLoader 0.7.4.2708 和 1.5.0b

Melon LayerCanvas 绑定 UiSettingsLayer，保持原先业务路径及旧版类型。 只在构建时或启动时选取对应模板和绑定。对象仍由原有场景或会话管理，无额外帧循环。核对旧模板、Melon 666 项、BepInEx 模板及对应入口的实机表现。
