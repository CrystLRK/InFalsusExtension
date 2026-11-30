# SkynoteJudgment.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteJudgment.cs`
> SHA256：`EA1C68FADF8A20EE9505526D8808EE6E45D9E059BE570846D58ED3977940AFB8`
> 代码行数：29

## 当前职责与数据流

Skynote独立判定只接受含边界±50ms的动作，成功grade6立即终态，过早动作忽略，晚于50ms未命中才grade1。输入delta明确为now-noteTime；Covers保持原横向范围。无提前候选或其它判定档，不修改普通Flick。纯函数无分配，验证覆盖精确边界/无输入/非有限值/终态幂等。

## 验证与范围

本轮三项统一整改已开工；上述为实现状态，离线与双加载器验证待完成，不代表实机通过。回退原dev901daede及backups/unified_hotreload_skynote_linkplay_20261129。测试计划见统一定稿与Skynote J01—J05/A01—A02。

## 成员入口

- 第6行：`internal static class SkynoteJudgment`
- 第8行：`internal static byte Candidate(double delta)`
- 第14行：`internal static bool Step(double delta, bool action, ref byte grade, ref bool final)`
- 第25行：`internal static bool Covers(double center, double width, double cursor)`
