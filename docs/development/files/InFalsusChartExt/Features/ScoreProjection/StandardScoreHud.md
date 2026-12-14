# StandardScoreHud.cs

> 源码：`InFalsusChartExt/Features/ScoreProjection/StandardScoreHud.cs`
> SHA256：`937538BCD91B83E44142149A8E4500BAB255A9B1EE1ECDEE1D86A2698AFC5822`
> 代码行数：274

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
