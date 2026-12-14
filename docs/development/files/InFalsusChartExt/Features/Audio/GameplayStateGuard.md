# GameplayStateGuard.cs

> 源码：`InFalsusChartExt/Features/Audio/GameplayStateGuard.cs`
> SHA256：`76E8F5E48F67B3DB008365C48E237F7566676952E978C0E4FCFCC487A6AB85CC`
> 代码行数：200

## 2026-12-14 谱尾保护 · 本轮变更与验证

Tick 核对扩展谱、编译代次和玩家身份后，按本局 JudgmentTail 准备窗口。SCREEN 和音频的既有延长规则保留，自动输入列表不再决定谱尾。身份失配或编译未完成时不写。重试或更换判定器时重新准备。离线验证第四档超时补数门限为 13 秒，覆盖空池、重试、仅界外键和密度尾点。实机待验。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `GameplayStateGuard`。保留 NativeRead、AudioOffset、布局和编译代次检查，不改谱尾时间。
