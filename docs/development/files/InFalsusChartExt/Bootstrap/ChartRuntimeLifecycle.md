# ChartRuntimeLifecycle.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Bootstrap/ChartRuntimeLifecycle.cs`
> SHA256：`8494A4C421E426DB25951DD0ACFA1A22A3157765E0BB562968282142F1CED735`
> 代码行数：147

## Skynote 当前实现（2026-11-29）

Skynote完整自有视觉/判定生命周期：hb两相仅剔除明确Skynote ID，普通对象列表保持；编译后绑定新运行体，跳过普通GroupedSlots/AutoplayDues以避免地键克隆和自动地面误判。TrackTick调用自有视觉，生命周期按场景/代次释放。视觉按组W(start)排序并二分当前窗口，负速/停速/预卷使用既有IndependentVisualClock；有界自有对象池、纹理/材质/网格所有权，noinput/noclip无原生记录。透明占位PNG作为IFCE.Skynote.png嵌入，不新增用户安装路径；必要音效沿已验证SkyFeedback能力与事件6，只成功时发出。失败限量英文日志，无采样探针。测试映射新判定/编译快照/资源/双加载器、中文用户流程。

## 类型、方法与配置入口

- 第12行：`internal static class ChartRuntimeLifecycle`
- 第17行：`internal static void OnSceneLoaded(int buildIndex, string sceneName)`
- 第21行：`internal static void MarkChartActive()`
- 第29行：`internal static void OnSceneUnloaded(int buildIndex, string sceneName)`
- 第37行：`internal static void Tick()`
- 第61行：`internal static void Dispose()`
- 第66行：`internal static void DisposeForChartTransform()`
- 第71行：`private static void Dispose(bool disposeChartContext)`
- 第122行：`internal static void DisposeForModUnload()`
- 第130行：`private static void Run(string name, Action action)`
