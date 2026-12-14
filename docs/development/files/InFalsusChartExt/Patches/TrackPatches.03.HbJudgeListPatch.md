# TrackPatches.03.HbJudgeListPatch.cs

> 源码：`InFalsusChartExt/Patches/TrackPatches.03.HbJudgeListPatch.cs`
> SHA256：`84F1914390410D7F37213C62AACB190B74843714C494FB8CA50038AB29B1F449`
> 代码行数：192

## Skynote 当前实现（2026-11-29）

Skynote完整自有视觉/判定生命周期：hb两相仅剔除明确Skynote ID，普通对象列表保持；编译后绑定新运行体，跳过普通GroupedSlots/AutoplayDues以避免地键克隆和自动地面误判。TrackTick调用自有视觉，生命周期按场景/代次释放。视觉按组W(start)排序并二分当前窗口，负速/停速/预卷使用既有IndependentVisualClock；有界自有对象池、纹理/材质/网格所有权，noinput/noclip无原生记录。透明占位PNG作为IFCE.Skynote.png嵌入，不新增用户安装路径；必要音效沿已验证SkyFeedback能力与事件6，只成功时发出。失败限量英文日志，无采样探针。测试映射新判定/编译快照/资源/双加载器、中文用户流程。

## 类型、方法与配置入口

- 第19行：`internal static class HbJudgeListPatch`
- 第24行：`private static bool Prepare() =>`
- 第29行：`private static System.Reflection.MethodBase TargetMethod() =>`
- 第38行：`private static void Prefix(`
- 第83行：`private static void Postfix(`

## 2026-12-10 回放定位与 SETCOLOR

本回放预览成功准备时，只清 Track._QnA 的绘制长度，判定列表继续原流程。

## 2026-12-14 本轮变更与验证

_hb 判定相即使只有无轨键也会过滤。生成相仍由独立视觉持有，回放清理保持。验证纯界外与混合谱。
