# StandardScoreHud.cs

> 源码：`InFalsusChartExt/Features/ScoreProjection/StandardScoreHud.cs`
> SHA256：`A6BC81245F936F6A192698F914E6560573BDE2D27683D4A0AFCD12FE8053E991`
> 代码行数：268

## 入口与所有权

插件 LateUpdate 驱动。当前实装 1.0.7 的 PE/metadata 双哈希和 _cd/_Dd 布局有效才进入。GameScene 与 LogicalNotePlayer 必须同属实际 Scene GameObject；仅采普通自由游玩的 GameScene、LogicalNotePlayer、_VD、_xe、_Uh 和 HUD 同一次主线程取样，要求反馈队列已排空、原 HUD 真分等于 _DCb，读取同一 compiled 当前 _cd/_Dd。分母使用 _Rb 的子范围长度，避免 marshaling Span 和缓存记录地址。启动身份由已验证尺寸与偏移的静态 _dN 栈上读取，避免每帧装箱，原 backing 尺寸按显示所有者读取。暂停、专属/遭遇及 Autoplay 局或无有效输入的快照隐藏。

## 输出与验证

从原 backing 读世界锚点，用插件独立 WorldSpace Canvas 显示 MAX 分。单独设置默认关闭，数字变化才格式化；单实例、场景卸载和插件卸载均有释放入口；先释放引用再销毁自有根，清理故障不会阻断现有场景或插件卸载。原 HUD、分数、Feedback、Results 和持久化保持只读。局部证据、回归与可见性实机流程在 implementation/assist/hud，源码回退 8bcab20。

## 0591d3d 实机反馈修订

删除单独的 MAX 界面。标准自由游玩开启时从 ScoreContainer._pCA 的显示分支写原 scoreText。以判定快照及真实分数校验预计终局分，增长沿原数字补间，切换及下降走原分数格式器。禁用与退场还原原显示及显示缓存，不写计分或成绩。
