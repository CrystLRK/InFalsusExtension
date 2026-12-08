# TrackPatches.01.TrackTickPatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/TrackPatches.01.TrackTickPatch.cs`
> SHA256：`D443BD431459E948B5A27D0DFA592D626FBA2441A821B91AAA0D7D154065C6B1`
> 代码行数：81

## Skynote 当前实现（2026-11-29）

Skynote完整自有视觉/判定生命周期：hb两相仅剔除明确Skynote ID，普通对象列表保持；编译后绑定新运行体，跳过普通GroupedSlots/AutoplayDues以避免地键克隆和自动地面误判。TrackTick调用自有视觉，生命周期按场景/代次释放。视觉按组W(start)排序并二分当前窗口，负速/停速/预卷使用既有IndependentVisualClock；有界自有对象池、纹理/材质/网格所有权，noinput/noclip无原生记录。透明占位PNG作为IFCE.Skynote.png嵌入，不新增用户安装路径；必要音效沿已验证SkyFeedback能力与事件6，只成功时发出。失败限量英文日志，无采样探针。测试映射新判定/编译快照/资源/双加载器、中文用户流程。

## 类型、方法与配置入口

- 第11行：`internal static class TrackTickPatch`
- 第14行：`private static bool Prepare() =>`
- 第18行：`private static System.Reflection.MethodBase TargetMethod()`
- 第25行：`private static void Prefix(`
- 第45行：`private static void Postfix(Il2Cppifapp.Game.Scenes.Game.Track __instance)`

Track.Update 前释放上一Hold 租约，原反馈与条体准备结束后接自有目标画面。

现有前置释放上一帧的原生天空画面租约。后置第一步在还原 RuntimeLead 之前读取本帧原生天空及括号租约，接近末尾时使用当前颜色与材质提交目标组的独立输出。运行时未增加原生 Hook。
