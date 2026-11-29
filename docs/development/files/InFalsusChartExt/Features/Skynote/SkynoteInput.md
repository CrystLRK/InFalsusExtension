# SkynoteInput.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteInput.cs`
> SHA256：`602F37ECFBD281D69CB55BFB0B07B2CB1CE1B3E361C2BB0959817086C3224709`
> 代码行数：36

## Skynote 当前实现（2026-11-29）

Skynote自有输入/判定状态机接入。只读左键边沿/滚轮，只有实际动作才消费本模块帧号，避免同帧较早无动作采样吞掉稍后输入；不消费原生输入。暂停/失焦/恢复首帧丢弃。绑定失败按当前plan/compiled owner停用一次，不每帧重新分配重试；新编译会清理重新绑定。单Tap载体/完整Flick候选、PEA成功后Consumed、失败回滚、Auto guard和每局清理保持；测试为输入门禁夹具/676编译断言/双loader/实机。

## 类型、方法与配置入口

- 第7行：`internal static class SkynoteInput`
- 第15行：`internal static void ObserveGate()`
- 第20行：`internal static bool ReadAction()`
- 第34行：`internal static void Suppress() { _armed = false; _frame = Time.frameCount; }`
