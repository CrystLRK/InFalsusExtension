# ReplayResultWrites.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayResultWrites.cs`
> SHA256：`EA84DCF4C7BD591B79471AEF870CAE138CCD11C63DF7DA1CF80AEC1F1A53B213`
> 代码行数：203

## 2026-12-10 回放修订

仅在已认证的原结果 Start 线程内保护当前存档的曲档最佳成绩、库存排序和添加、掉落更新及三个结果存档委托。正式成绩 out 采用提交前读取的既有成绩。以原生构建摘要、方法签名、实际 Harmony 前置和指令同时确认接入。两加载器共用 HarmonyLib.Harmony 的明确类型名。
