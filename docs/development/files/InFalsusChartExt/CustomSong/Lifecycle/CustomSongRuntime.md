# CustomSongRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Lifecycle/CustomSongRuntime.cs`
> SHA256：`36FDB2B99DAA08997E50539DE04841A65740CAA43486ED58B1F20C80972BC1A2`
> 代码行数：422

## 类型与职责

InstalledCustomLibrary建立BaseName、逻辑谱名、ParserKey和runtime SongId四种索引，持有Plan以及当前选择；Select同步歌曲预览片段，ClearSelection只撤销当前选择有效位。TryGetSongForAudioName使用文件stem精确匹配已安装baseName或逻辑配置ID，不做子串匹配；ChartLogicalKey沿既有文件名去扩展名规则。

CustomSongRuntime是custom整库安装、已验证blueprint与每局读取的共同所有者；Gate保护启动/发布/清理，普通原版库不由它替换。ScanIfNeeded等待已批准迁移和原生启动路由就绪，再单次建立CustomLibraryStartupJob；Tick在Unity主线程推进probe、启动路由、安装器、成绩/音频/封面服务，不等待worker。GetCompleted/ClaimGeneration后先保留_preparedLibrary/_initialGeneration；MarkInstalled校验同一Plan和路由，把完整已验证库与索引发布，并把初始资源代转交Generations。空库同样有明确代次。

## 初始资源与失败边界

StartupJob成功时所有plan媒体路径属于只读输入镜像；缓存IO失败回原启动检查，CanRestore=false使完整热重载不可用。Generations只管理活动/退役资源所有者，不代替原生数组、成绩或菜单事务。当前没有设置按钮或实际换库接入，不能宣称完整重载完成。

TryGetValidatedChart要求已安装Plan与_validated.Plan同对象、传入Chart仍为当前逻辑索引对象，才返回该代冻结blueprint。TryGetChartByAnyKey只组合既有逻辑/Parser查询；GetPayload明确拒绝旧Span路径，GetTemplateParserKey保留模板入口。选择与模板不从磁盘热读替代blueprint。动态文字、PackScene Awake分别交既有安装服务。

Dispose取消启动任务、清除验证/安装/选择索引，按原顺序重置音频/成绩/封面/包资源，再退役尚未安装与活动资源代；MarkStartupFailed只一次撤销新库准备、保护原库并显示正常失败提示，不把错误当空库发布。读写原生/Unity对象只经现有服务，worker不访问它们。

## 所有权、性能与验证

一份初始任务、一个已安装代；镜像IO及编译预算由PreparationJob约束，正常查找字典，原audio-name兼容回退仍沿既有循环，不加逐帧全谱解析。共享入口失败不得把旧局或未完成代公开；测试需覆盖启动缓存失败、空库、安装异常、每局身份、切谱/Mod卸载和后续换库失败恢复。三项评估：所有歌曲/难度同路径、custom范围不改普通路径、单worker有界准备；真实启动耗时和双loader运行仍待用户。完整回退901daede/before ZIP/bundle，未部署或启动游戏。

## 目标重载绑定

新增ReloadBinding只由整代事务构造/调用，捕获旧自有运行引用/字典，提前建新代索引。Publish核原所有者后同代替换，Restore归还旧映射；不触Generations提交/原版算法或普通启动。Runtime同时保存原validated/prepared/plan/installed/report及Mod选择；Installer保留官方基线，不调用ResetInstalledSongInfo清除它。只有最终菜单就绪才能提交资源代，任何中途错误需逐项恢复。O(n)在主动准备，纳入外层综合预算；T13/T14原生及所有权故障仍待验。

完整重载生命周期：CustomSongRuntime.Tick在Installer后推进单请求，Dispose先停协调器再释放Generation/菜单。Mod.OnGUI显示目标事务结果/重启提示。设置入口由AutoplaySettingsOverlay自有按钮提供，不改正常设置/游玩逻辑。T01/T11/T13/T16待实际测试，先不部署。

MarkInstalled成功转交初始代后立即Dispose/null启动Job（已领取代不被销毁），防启动Task.Result长期强引用第一代冻结图/镜像而绕过两代预算；_scanCompleted仍保持，正常初始化不重复。

## 1.0.0 已打开页面的难度名称语言刷新

Tick 在既有库事务后调度难度外观的活动语言读取；由外观消费者检查是否存在页面绑定并限频，从当前游戏语言更新已有标签。与正式游玩、解锁、原设置面板及共享材质无耦合。统一验收包含打开的目标页面随生效语言刷新，以及同一曲库代次、替换代次和场景清理。

## 4fc930a 实机反馈修订

在现有主线程 Tick 提交已等到原版实际材质的局部覆盖，以及重试还未解绑的扩展纹理。无待办时不搜索场景。

## 2026-12-17 1.5 包内列表、界面与加载页

安装时按当前歌曲、蓝图和别名发布 JacketLargeTexture。同图多档复用，原有材质分开。发布失败按本次值逆序撤销。空库也轮转检查退役图，每帧上限四张。检查切歌、重载和晚归还。
