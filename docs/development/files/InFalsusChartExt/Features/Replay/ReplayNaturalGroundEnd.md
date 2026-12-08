# ReplayNaturalGroundEnd.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayNaturalGroundEnd.cs`
> SHA256：`A34D6D6DE9465A315AA7B2C6461306FA56B7B22DBC3E85CBCBFA10352655398D`
> 代码行数：86

普通自由游玩只读终点见证。终点判定前记录同一局已齐全的真实判定分类及分母。同帧实读同一判定模式、同一计分对象和完全不变的计数，并确认 _NEA 由 2 到 1、GameScene 由游玩到结束，才承认自然到尾。按普通模式排除失败及模式主动结束，已齐全的计数排除本次强填。没有新增 Hook。
