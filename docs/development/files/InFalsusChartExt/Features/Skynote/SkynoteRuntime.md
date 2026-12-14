# SkynoteRuntime.cs

> 源码：`InFalsusChartExt/Features/Skynote/SkynoteRuntime.cs`
> SHA256：`6C188B06C71E027D36DDD376792ACE00C91123A3C6D2BAA0D6BDE70285633308`
> 代码行数：447

## 2026-12-08 自有判定录制观察

调用方持有的真实录制尝试可以按当前 ChartRuntimeFrame、判定实例和编译序列绑定观察。一次原 AfterNativeJudge 至多报告一个实际被自有消费者评估的光标和动作；终结记录须经已有呈现入队、Consumed 和 Done 提交。无活动记录、原记录身份不符、事务失败或重编译均不能形成未来可保存的部分轨迹。关闭 F8 偏好、检测到时间倒跳或启用 Autoplay 时收束对应自有尝试。当前没有自动启动录制的生产调用方。

## 2026-12-01 当前三项统一修订

AfterNativeJudge的Due提前入Active改为SkynoteJudgment.WindowMs，和Candidate共享100ms门槛。输入/焦点/暂停/Auto成绩保护、当前池ResolveCurrentRecord、反馈事务/失败回滚、真实lane音效及特效保持。仍按游标与Active清理，无全谱每帧扫描；平面/3D同一路径。

以下旧窗口/旧入口细节仅作历史，当前以本节为准。


## 现行职责（2026-12-01 直接材质Shader引用）

AfterNativeJudge先读取/清理手动动作，用GameplayGate守住游玩/暂停；完整自动Enabled&&!GroundOnly才可继续后台，在原当前plan/player/compiled就绪后EnsureRunGuard成功才绕过focus。非自动/GroundOnly/guard失败且失焦仍return；自动不要求finite鼠标cursor，时间必须finite。原Due/Active/晚帧最高判定/当前记录池/事务回滚/队列/MarkUsed/音效光效/Done全部保持，只分离误用的手动焦点门禁，不改原生Hook和共享Auto。

## 所有权、性能与测试

只读当前Flick模板字段，不改原版组件或材质；Geometry/定位/判定/计分/音效不变。至多16来源检查一次、每owner成功取证最多2条，验证后移除成功取证、保留失败提示；共享有限资源和双层owner清理保持。对应实际生产源码链接检查/Find空负对照/原材质不变/来源隔离/原几何位置回归/双构建；Unity原生与GPU仍待用户。回退本轮implementation-before及完整配套。

## 历史（冲突以现行职责为准）

## 现行职责（2026-12-01 三角光效同步）

独立Skynote判定与当前记录提交；仅成功命中后的视觉调用改为Request。

## 数据流、所有权及生命周期

grade/final事务、队列回滚、Tap音效及当前记录解析不变；成功后仅登记自有光效，不在判定回调创建Unity网格或固定world。

## 性能、边界与测试映射

B01实际记录池/计分与事件提交回归；源码字节差异限定一处调用名。

仅自有Skynote视觉，不改变原生正常音符/计分/材质/对象池。实机待用户验收，离线模拟与双构建不替代实机。修改前像backups/skynote_triangle_sync_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责（2026-12-01）

F04：当前记录事务与Tap音效保持，成功grade6提交后单向发出自有命中光效。

## 入口、数据流、所有权及生命周期

AfterNativeJudge只有当前record写入与原生反馈入队成功、Consumed/Done已提交后调用TrySpawn；队列失败回滚仍不发光效，Miss/noinput/提前输入不发。视觉异常由自有运行体隔离，不反向带偏计分。

## 性能、原生边界与测试映射

T05及既有记录池649断言/2477大谱映射回归；新增光效依赖模拟需明确，不把边界模拟当原生实机。原记录生命周期修复不变。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责

Skynote单Tap判定、源归属和当前记录池事务。

## 入口、数据流、状态与生命周期

InstallOwnedSource/InstallParsedSource登记真实来源并切谱重置；BeginCompile使同player旧序号失效；OnChartCompiled验证载体、当前池单记录及唯一地址后原子发布，RequireReady保持开始门禁。IsCurrent/OwnedPlan/IsManagedFor隔离foreign；SideView服务既有载体过滤，IsSettled/IsVisualCurrent服务自有视觉。

AfterNativeJudge仅扫描Due已进入前50ms窗口的Active，调用ResolveCurrentRecord从当前_XC取Memory，与_cd数组、_Dd有效数量、池切片/实际容量、记录全局索引逐项相符才使用。Binding仅持Note/Native/Done/RecordErrorLogged，不持Record；同compiled换池无需重新建立源身份。

判定写grade/final、入队当前recordIndex、失败回滚使用同一记录，finally GC.KeepAlive(memory)保活。成功入队后才Consumed/Done并发Tap音效。坏当前切片返回常量错误，仅该Binding限次提示与跳过，可在修复切片后重试；不每帧造异常，不阻塞其它Active。ResetBindings/ResetForChartSwitch释放表/输入/来源，旧描述中的永久record锁存已退役。

## 原生与隔离边界

读生成包装器_T._XC/_cd/_Dd，_cH stride40，array header32/length24，grade32/final33；当前1.0.7b的_db(0x528840)按_cd切片与_Dd返回活跃池，已用匹配GameAssembly核实。没有新增原生Hook或写普通记录。单记录失败不触发其它模块；输入/±50ms/同押/Auto成绩保护/音效既有合同保持。

## 性能与验证映射

绑定/当前池649检查；574个Skynote混入2477记录、非零池index、两次换池、旧池不写、全局索引移动、无重复结算、坏键/切片隔离与恢复、队列失败回滚、旧来源和50ms合同。1000次坏记录重复处理在管理边界夹具0分配；生成包装器的实际原生分配/输入/队列仍是实机边界，不能声称运行时零GC。

本轮仅开发候选，尚未Git或部署；前像backups/skynote_record_center_warp_20261130。

## 历史说明（与上述冲突时以上述为准）

## 当前职责与入口（四项修复）

独立编译身份、side视图、原子绑定与既有精确50ms判定；源准入和ready状态分开。

入口：InstallOwnedSource、InstallParsedSource、BeginCompile、OnChartCompiled、RequireReady、AfterNativeJudge、ResetForChartSwitch。

## 状态、所有权和性能

foreign编译不Reset旧表；同player重编译序号立即使旧消费失效；全表/独占record通过才开启输入。无逐帧重绑/全谱扫描，切谱清理全部自有引用。

## 原生与测试边界

F02/T03-T06；47检查，旧生产在非零Memory index夹具明确失败。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 当前职责与数据流

每局绑定唯一单Tap原生记录，判定活动窗口从前50ms进入。使用now-noteTime，Auto取0ms目标样本；记录与呈现成功入队后才Consumed和Done，失败还原记录。grade6成功用真实LaneFirst发Tap音效。输入/同押/暂停、组时钟与每局所有权保持；切谱撤销原订阅并清理列表，无逐帧全谱扫描。

## 验证与范围

本轮三项统一整改已开工；上述为实现状态，离线与双加载器验证待完成，不代表实机通过。回退原dev901daede及backups/unified_hotreload_skynote_linkplay_20261129。测试计划见统一定稿与Skynote J01—J05/A01—A02。

## 成员入口

- 第9行：`internal static class SkynoteRuntime`
- 第11行：`private sealed class Binding`
- 第14行：`internal int Side;`
- 第15行：`internal int Position;`
- 第16行：`internal bool Done;`
- 第19行：`private static SkynotePlan _plan;`
- 第20行：`private static IntPtr _owner;`
- 第21行：`private static readonly Dictionary<long, Binding> Bindings = new();`
- 第22行：`private static readonly List<Binding> Due = new();`
- 第23行：`private static readonly List<Binding> Active = new();`
- 第24行：`private static int _cursor;`
- 第25行：`private static int _errors;`
- 第26行：`private static bool _failed;`
- 第27行：`private static double _lastNow = double.NaN;`
- 第29行：`internal static SkynotePlan CurrentPlan => ChartRuntimeContext.IsActive`
- 第31行：`internal static bool IsManaged(long id) => CurrentPlan?.NativeIds.Contains(id) == true;`
- 第32行：`internal static bool IsSettled(long id) => Bindings.TryGetValue(id, out var binding) && binding.Done;`
- 第34行：`internal static void OnChartCompiled(Il2Cppifapp.Game.LogicalNotePlayer player)`
- 第86行：`internal static unsafe void AfterNativeJudge(Il2Cpp_E._VD judge)`
- 第179行：`internal static void ResetForChartSwitch()`
- 第186行：`private static void LogError(Exception error)`

## 2026-11-30 四项修复实施

F02：源身份与独立compile序号准入，异谱回调不重置有效绑定；同指针重填失效，真实side视图/载体时间/单宽/唯一record完整校验，临时表通过后一次发布。输入与视觉仅已就绪消费，无逐帧重绑；自有源根至切谱退役，失败限次带差异。

## 2026-11-30 四项修复实施

F02自查：先完整验证所有side视图再发布只读载体视图，随后构建判定临时表。自有源的绑定失败仍保持正确载体隔离，已就绪表不半发布；开始/重开仍以RequireReady拒绝失败局。

## 2026-11-30 四项修复实施

F02自查：完整40字节record布局验证成功后才准许发布和输入；绑定失败每次明确编译一次记录，不被历史五条上限吞掉，运行时异常原有限次规则保持。

## 2026-11-30 四项修复实施

F02独立自查：不同Skynote还必须拥有不同record地址，防多个ID借同一判定槽；record索引64位计算。完整临时表提交和失败后下一局恢复保持。

## 2026-11-30 当前记录池、完整中心与积分空间修订

现行合同：Binding仅缓存源描述与原生note槽，不保存Record裸地址。编译仍完整校验单记录与唯一地址；ResolveCurrentRecord在每次待判消费从当前_XC解析，并与当前_cd/_Dd核数组、Memory边界及全局索引。使用同一当前记录写grade/final、入队、失败回滚，finally保活Memory；仅成功入队后Done/Consumed。源/key/编译世代与输入/判定/音效合同保持，旧“编译锁存Record地址”描述仅历史。只对当前Active记录O(1)读取，不每帧全谱重绑；真实互操作分配需测。

## 2026-11-30 当前记录池、完整中心与积分空间修订

独立自查补强单记录失败隔离：ResolveCurrentRecord对坏slice返回常量错误而非每帧抛异常，编译失败仍原子拒绝；游玩仅该Binding一次有界提示并跳过，保留后续恢复机会，不阻断同帧其它有效Skynote。RecordErrorLogged随Binding切谱释放，缺键也走该边界。当前记录/入队/回滚与KeepAlive合同保持；避免坏对象持续异常分配。

扩展自动天空使用统一的可用性判断。ENGINE 需确认本局设备接收器归属，录制排除仍按会话自动模式。

人工局读取实际设备动作并在判定入口观察。观看局只读取当前录制求值的动作，继续使用既有命中计算。

## 2026-12-10 回放定位与 SETCOLOR

历史回放追赶仍发布判定状态，只跳过独立瞬态。

## 2026-12-13 天空镜像与自动判定

CollectTargets 二分取已绑定 Due 的局部时间窗。ENGINE 依据实际 CursorX 在 ±100ms 内产生本帧一次点击，交给既有 Step 处理所有覆盖者。普通 Auto 保持精确，回放保留录制动作。倒退和换谱丢弃帧状态。验证重叠、超窗、纯视觉键和区间重载。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0008`, `IfceRef0010`, `IfceRef0012`, `IfceRef0021`, `IfceRef0024`, `IfceRef0026`, `IfceRef0028`, `IfceRef0030`, `IfceRef0034`, `IfceRef0062`, `IfceRef0222`, `IfceRef0223`, `IfceRef0224`, `IfceRef0233`, `IfceRef0248`, `IfceRef0266`, `IfceRef0267`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
