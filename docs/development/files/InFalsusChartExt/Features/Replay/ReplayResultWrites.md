# ReplayResultWrites.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayResultWrites.cs`
> SHA256：`1B2582C6D9FDCD27760CE4074105559856C7C21673A0A891BCA3A68A11B150E9`
> 代码行数：200

## 2026-12-10 回放修订

仅在已认证的原结果 Start 线程内保护当前存档的曲档最佳成绩、库存排序和添加、掉落更新及三个结果存档委托。正式成绩 out 采用提交前读取的既有成绩。以原生构建摘要、方法签名、实际 Harmony 前置和指令同时确认接入。两加载器共用 HarmonyLib.Harmony 的明确类型名。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `ReplayResultWrites`。仍检查结算和写入保护是否就绪，不改变成绩写入规则。
