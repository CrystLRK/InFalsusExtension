# ReplayNaturalGroundEnd.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayNaturalGroundEnd.cs`
> SHA256：`ABC398D2B9B53D1AE0359B1CF5DACE6464A5E6F6C71AB0ADDD99EECA6A9EC4F8`
> 代码行数：145

普通自由游玩只读终点见证。终点判定前记录同一局已齐全的真实判定分类及分母。同帧实读同一判定模式、同一计分对象和完全不变的计数，并确认 _NEA 由 2 到 1、GameScene 由游玩到结束，才承认自然到尾。按普通模式排除失败及模式主动结束，已齐全的计数排除本次强填。没有新增 Hook。

## 2026-12-14 字形及录制诊断

记录最后候选时钟、总数和末帧核对结果。保留同帧同对象与强制补数前检查。验证完整含 Miss、跨时、最后一判、中退和强补。

最后一次候选不足区分场景、判定阶段、场景阶段与统计读取。终点时间和统计仅来自最后一次成功读取，不放宽完成条件。

## 2026-12-14 回放末判与分段采样

TryArm 在原终点保留判前已满或分类自洽的待汇总样本。TryConfirm 同帧核对场景、判定器、编译对象、成绩、模式和终点。MatchesAggregation 对已满样本要求完全不变，对待汇总样本要求各类不减、分类增量匹配且最终齐全。验证末判、强补与对象换代。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0010`, `IfceRef0026`, `IfceRef0028`, `IfceRef0034`, `IfceRef0222`, `IfceRef0225`, `IfceRef0226`, `IfceRef0229`, `IfceRef0267`, `IfceRef0270`, `IfceRef0271`, `IfceRef0276`, `IfceRef0277`, `IfceRef0293`, `IfceRef0294`, `IfceRef0295`, `IfceRef0296`, `IfceRef0297`, `IfceRef0298`, `IfceRef0299`, `IfceRef0300`, `IfceRef0301`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

在标准模式检查中使用新类型映射，保持非目标模式排除和原有记录边界。
