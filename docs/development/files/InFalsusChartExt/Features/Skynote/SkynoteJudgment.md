# SkynoteJudgment.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteJudgment.cs`
> SHA256：`FFE59200F7755337673DDDCDED0F075FA077A1E658BB310482754657EE054457`
> 代码行数：31

## 2026-12-01 当前三项统一修订

WindowMs统一为100.0，Candidate含边界±100均6，早于-100返回0，晚于+100返回1；Step保持早输入忽略、必须有效动作才能命中、终态不重复，Covers不变。Runtime共同引用提前Active门槛，Auto仍采delta0。纯函数不分配，不改Flick/长条判定；验证±100/±100.001、非有限值、早输入后命中、无输入Miss。

以下旧窗口/旧入口细节仅作历史，当前以本节为准。


## 当前职责与数据流

Skynote独立判定只接受含边界±50ms的动作，成功grade6立即终态，过早动作忽略，晚于50ms未命中才grade1。输入delta明确为now-noteTime；Covers保持原横向范围。无提前候选或其它判定档，不修改普通Flick。纯函数无分配，验证覆盖精确边界/无输入/非有限值/终态幂等。

## 验证与范围

本轮三项统一整改已开工；上述为实现状态，离线与双加载器验证待完成，不代表实机通过。回退原dev901daede及backups/unified_hotreload_skynote_linkplay_20261129。测试计划见统一定稿与Skynote J01—J05/A01—A02。

## 成员入口

- 第6行：`internal static class SkynoteJudgment`
- 第8行：`internal static byte Candidate(double delta)`
- 第14行：`internal static bool Step(double delta, bool action, ref byte grade, ref bool final)`
- 第25行：`internal static bool Covers(double center, double width, double cursor)`
