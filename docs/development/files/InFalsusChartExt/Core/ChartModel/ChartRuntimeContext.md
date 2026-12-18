# ChartRuntimeContext.cs

> 源码：`InFalsusChartExt/Core/ChartModel/ChartRuntimeContext.cs`
> SHA256：`5A5BE8BBC862C51895E5AF3CCC0895BA727C08097C98DB32E84D024B682120ED`
> 代码行数：209

## Skynote 当前实现（2026-11-29）

Skynote新增独立Plan/描述符及0x04000000入口。两个编译流程在分区前提取天空几何，分区后绑定正常ID并准备lane1/width1的单Tap记录；noinput/noclip由Skynote完整视觉所有者持有，不进入普通视觉/记录。Ingress→冻结schema→每局新图→RuntimeFrame转交完整计划；运行指针不进冻结快照。SkynoteJudgment采用独立含边界±50ms单档大EXACT，过早输入忽略，晚于50ms才Miss。普通对象无标记时原流程保持。计划建立为线性/排序，判定纯函数无分配；测试映射Skynote独立状态机、编译/快照及双加载器。

## 类型、方法与配置入口

- 第6行：`internal sealed class ChartRuntimeFrame`
- 第19行：`internal void Dispose()`
- 第37行：`internal static class ChartRuntimeContext`
- 第49行：`internal static void Begin(ChartIngressResult ingress)`
- 第55行：`internal static ChartRuntimeFrame Prepare(`
- 第82行：`internal static void InstallPrepared(`
- 第100行：`internal static void DiscardPrepared(`
- 第109行：`private static void LogCurrent()`
- 第129行：`internal static void ResetForChartSwitch()`
- 第135行：`private static void DisposeCurrent()`

## 2026-12-13 跨侧键初始化

CrossingsRestored 只属于本次 ChartRuntimeFrame。编译开始重置，目标全部恢复后置位。切谱随帧释放，无跨局地址。

## 2026-12-13 天空镜像与自动判定

本局 SkyMirrored / SelectiveVisualsMirrored 防止重复编译反转。IndexBombAreas 只取有判定归属的按起始时间排序的 Members，供滑动窗口使用。释放不跨局。验证整曲、练习重载与切谱。

## 2026-12-14 字形及录制诊断

只在安装与释放边界管理本局诊断。离线准备不占用正在游玩的诊断。检查换场。

## 2026-12-14 本轮变更与验证

ChartRuntimeFrame.Outside 仅本次编译持有，Dispose 释放。复核切谱与重编译不复用旧槽。

## 2026-12-14 谱尾保护 · 本轮变更与验证

JudgmentTail 保存本局编译后的玩家标识、编译代次及末判时间。编译前和 Dispose 归零，无跨局记录池引用。验证同指针重试、失效及非扩展谱旁路。

## 2026-12-18 镜像、头部方括号与面板输入

ChartRuntimeFrame 在 Prepare 接收排序完成的 SkyBlock 成员，IndexBrackets 按模式、时间组、作者组一次建立首段集合，HasBracket 只按成员编号查询。预览与游玩共享，练习切片从当前计划重建。Dispose 清空集合和 BombsMirrored。无序列化字段或新增原生读写。验证重试、旧快照、跨组与 2 ms 边界。

## 2026-12-18 免判组首方括号

ChartRuntimeFrame.PracticeSkyHeads 仅引用本次练习完整谱的免判括号归属，Dispose 清空。镜像只重建 SkyGeometry。可判定路径 IndexBrackets 保持，未增加原生访问。验证切谱、重进与镜像。
