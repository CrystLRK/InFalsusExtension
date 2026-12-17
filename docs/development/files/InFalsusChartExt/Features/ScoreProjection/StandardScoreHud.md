# StandardScoreHud.cs

> 源码：`InFalsusChartExt/Features/ScoreProjection/StandardScoreHud.cs`
> SHA256：`4E6542936ADA8857285D698CEE655F1EC2A628FB4416772A6CC95F15C18A844D`
> 代码行数：280

## 入口与所有权

插件 LateUpdate 驱动。当前实装 1.0.7 的 PE/metadata 双哈希和 _cd/_Dd 布局有效才进入。GameScene 与 LogicalNotePlayer 必须同属实际 Scene GameObject；仅采普通自由游玩的 GameScene、LogicalNotePlayer、_VD、_xe、_Uh 和 HUD 同一次主线程取样，要求反馈队列已排空、原 HUD 真分等于 _DCb，读取同一 compiled 当前 _cd/_Dd。分母使用 _Rb 的子范围长度，避免 marshaling Span 和缓存记录地址。启动身份由已验证尺寸与偏移的静态 _dN 栈上读取，避免每帧装箱，原 backing 尺寸按显示所有者读取。暂停、专属/遭遇及 Autoplay 局或无有效输入的快照隐藏。

## 输出与验证

从原 backing 读世界锚点，用插件独立 WorldSpace Canvas 显示 MAX 分。单独设置默认关闭，数字变化才格式化；单实例、场景卸载和插件卸载均有释放入口；先释放引用再销毁自有根，清理故障不会阻断现有场景或插件卸载。原 HUD、分数、Feedback、Results 和持久化保持只读。局部证据、回归与可见性实机流程在 implementation/assist/hud，源码回退 8bcab20。

## 0591d3d 实机反馈修订

删除单独的 MAX 界面。标准自由游玩开启时从 ScoreContainer._pCA 的显示分支写原 scoreText。以判定快照及真实分数校验预计终局分，增长沿原数字补间，切换及下降走原分数格式器。禁用与退场还原原显示及显示缓存，不写计分或成绩。

## c886927 实机修订

实机验收开启了自动游玩。此前显示门禁拒绝启用 Auto 或出现过模拟输入的标准局，导致即使已开启显示设置也继续显示原分数。本版本保留普通自由游玩身份、实时判定快照和原 _pCA 数字显示路径，对人工及模拟输入一律按同一真实判定数据算当前可达终局分。计分记录、结算和自动游玩存档保护均由各自原路径处理。

## 2026-12-12 练习区间、流速与可达分

在普通场景启用检查外，允许已确认归属的练习播放实例。保留原生 HUD、原分一致性检查和离开时的真实分恢复。

## 2026-12-12 练习与回放控制改版

TryReadJudgments 复用当前局实例与记分对象的布局检查，排除回放。只读快照独立于可达分投影，不改写分数。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `StandardScoreHud`。保留 NativeRead 和字段偏移核对，计分与投影公式不变。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0075`, `IfceLookup0132`, `IfceLookup0133`, `IfceLookup0134`, `IfceLookup0135`, `IfceLookup0136`, `IfceLookup0137`, `IfceLookup0138`, `IfceRef0001`, `IfceRef0008`, `IfceRef0010`, `IfceRef0024`, `IfceRef0026`, `IfceRef0028`, `IfceRef0034`, `IfceRef0064`, `IfceRef0140`, `IfceRef0144`, `IfceRef0214`, `IfceRef0222`, `IfceRef0224`, `IfceRef0226`, `IfceRef0267`, `IfceRef0270`, `IfceRef0271`, `IfceRef0276`, `IfceRef0277`, `IfceRef0285`, `IfceRef0293`, `IfceRef0294`, `IfceRef0295`, `IfceRef0296`, `IfceRef0297`, `IfceRef0298`, `IfceRef0299`, `IfceRef0300`, `IfceRef0301`, `IfceRef0362`, `IfceRef0363`, `IfceRef0364`, `IfceRef0365`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

在标准模式检查中使用新类型映射，保持非目标模式排除和原有记录边界。

## 2026-12-17 轨道池、HUD 与回放版本提示

自制进谱与两项 HUD 统一引用 NativeLayoutCatalog 的模板尺寸。旧 440、新 456，原生校验与栈缓冲同长，HUD 复核静态字段类型，保留快照、场景和恢复逻辑。手动和普通 Auto 分别开关并检查终局。
