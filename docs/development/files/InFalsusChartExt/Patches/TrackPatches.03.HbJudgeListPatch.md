# TrackPatches.03.HbJudgeListPatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/TrackPatches.03.HbJudgeListPatch.cs`
> SHA256：30C44EE00B0A60116C54813C3A91A56A0D04D834D332FD2E3F4FE12718208A44
> 代码行数：188

## Skynote 当前实现（2026-11-29）

Skynote完整自有视觉/判定生命周期：hb两相仅剔除明确Skynote ID，普通对象列表保持；编译后绑定新运行体，跳过普通GroupedSlots/AutoplayDues以避免地键克隆和自动地面误判。TrackTick调用自有视觉，生命周期按场景/代次释放。视觉按组W(start)排序并二分当前窗口，负速/停速/预卷使用既有IndependentVisualClock；有界自有对象池、纹理/材质/网格所有权，noinput/noclip无原生记录。透明占位PNG作为IFCE.Skynote.png嵌入，不新增用户安装路径；必要音效沿已验证SkyFeedback能力与事件6，只成功时发出。失败限量英文日志，无采样探针。测试映射新判定/编译快照/资源/双加载器、中文用户流程。

## 类型、方法与配置入口

- 第19行：`internal static class HbJudgeListPatch`
- 第24行：`private static bool Prepare() =>`
- 第29行：`private static System.Reflection.MethodBase TargetMethod() =>`
- 第38行：`private static void Prefix(`
- 第83行：`private static void Postfix(`

显式主组 Alpha 通过已有 Flick spawn owner 索引普通主组平面槽。只有原 spawn 对象匹配才运行已有 Flick 滤器；各类型原判定和原生轨道反馈按现有入口执行。具名时间组原生时间 warp 的准入保持原逻辑。

