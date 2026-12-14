# ChartRuntimeLifecycle.cs

> 源码：`InFalsusChartExt/Bootstrap/ChartRuntimeLifecycle.cs`
> SHA256：`DE3C3F1AD2B7EEB70341AA3A93BAF40FDB922A97B03B3C6DB9EE4EBB6B6ED9C1`
> 代码行数：155

## 现行职责（2026-12-01）

F04：只在既有自有清理序列登记Skynote命中光效退役。

## 入口、数据流、所有权及生命周期

Dispose在skynote网格清理后调用SkynoteHitEffectRuntime.ResetForChartSwitch；原OnSceneUnloaded延迟、Track非空检查、其它音频/背景/全局清理顺序保持。

场景退出和谱面替换时同时释放原生天空目标组的独立画面副本及其自有材质，先恢复当前帧由副本接管的源 Renderer 状态。

## 性能、原生边界与测试映射

T05切谱/退出/重载自有光效释放；原生命周期策略未扩展或改写，无新原生Hook。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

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

新增完整热重载只读门禁：请求HasNativeOwnership包含hand-off/model/prepared，Routes.HasReloadBlocker保护非终态及仍有原生根的失败请求；Lifecycle.IsSceneCleanupPending暴露实际延迟清理状态。不主动取消正常请求/不修改原清理算法，按钮需等真实根与pending收束，不能只等三帧。无新扫描/状态改写，验证T01/T11/T12/T13。

退场和换谱清理中央普通 Hold 自有画面，并归还即将回池的原目标渲染器。

## 2026-12-10 回放修订

谱面清理仅退役应范围内的等级控件，保留原选曲已完成的绑定。扩展卸载执行完整恢复。

## 2026-12-10 回放定位与 SETCOLOR

场景卸载后的延迟清理等待活跃轨道，回放换代使用同一曲谱发布入口。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-14 自制评级

MarkChartActive 重置上局资格，Dispose 仅释放未自然完局的身份，保留过场中待确认的结果。

静态核对范围为四槽元数据、默认关闭与新手打收录的相关调用。无每帧整库排序，无原生历史回填。未运行游戏或打包器。
