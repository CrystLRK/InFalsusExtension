# SkynoteRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteRuntime.cs`
> SHA256：`4348494060F09305B61B14A22A96C8842751D0B30328F984E8A2C98D4D8E57FD`
> 代码行数：187

## Skynote 当前实现（2026-11-29）

Skynote自有完整运行路径。单记录Tap载体、Flick完整候选状态/动作广播、自动模式guard与目标中心反馈、队列失败回滚、Consumed最终收束；视觉在Flick天空平面按组W排序二分，只有本模块自有网格/材质/纹理和峰值复用池。网格显式白色顶点，避免shader缺省色不确定；Auto命中反馈用音符中心，不改共享天空光标。noinput/noclip无原生记录，暂停/失焦/重进由同一代次所有者释放。输入16/编译状态676/打包3首回读/双loader与中文用户流程对应；实际画面与性能仍待用户。

## 类型、方法与配置入口

- 第9行：`internal static class SkynoteRuntime`
- 第11行：`private sealed class Binding`
- 第21行：`private static readonly Dictionary<long, Binding> Bindings = new();`
- 第22行：`private static readonly List<Binding> Due = new();`
- 第23行：`private static readonly List<Binding> Active = new();`
- 第31行：`internal static bool IsManaged(long id) => CurrentPlan?.NativeIds.Contains(id) == true;`
- 第32行：`internal static bool IsSettled(long id) => Bindings.TryGetValue(id, out var binding) && binding.Done;`
- 第34行：`internal static void OnChartCompiled(Il2Cppifapp.Game.LogicalNotePlayer player)`
- 第84行：`internal static unsafe void AfterNativeJudge(Il2Cpp_E._VD judge)`
- 第175行：`internal static void ResetForChartSwitch()`
- 第182行：`private static void LogError(Exception error)`
