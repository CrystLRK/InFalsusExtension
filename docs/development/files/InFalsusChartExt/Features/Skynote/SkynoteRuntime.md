# SkynoteRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteRuntime.cs`
> SHA256：`70A94C1BEA331B1F1F8CF42E5D649B3DE82A99EA7D6D2A1C1D7BE75DD136B212`
> 代码行数：189

## Skynote 当前实现（2026-11-29）

Skynote独立每局计划、单Tap载体和完整Flick候选状态；OnChartCompiled成功绑定后Start只读原始输入订阅，绑定失败或ResetForChartSwitch时Stop移除，普通对象及原生输入不变。AfterNativeJudge读取同帧动作位并广播当前活跃时间窗；最终记录通过独立PEA队列呈现/计分，成功后Consumed，入队失败回滚。Auto/Engine沿既有score guard。每局图/compiled owner严格绑定，切谱清状态；判定时间窗有界，无每帧全谱扫描。测试映射真实编译/冻结/原生值/状态机677项和原始事件时序夹具、Input/Motion/Auto三首实机。

类型与方法：
- private static readonly Dictionary<long, Binding> Bindings = new();
- private static readonly List<Binding> Due = new();
- private static readonly List<Binding> Active = new();
- internal static bool IsManaged(long id) => CurrentPlan?.NativeIds.Contains(id) == true;
- internal static bool IsSettled(long id) => Bindings.TryGetValue(id, out var binding) && binding.Done;
- internal static void OnChartCompiled(Il2Cppifapp.Game.LogicalNotePlayer player)
- internal static unsafe void AfterNativeJudge(Il2Cpp_E._VD judge)
- internal static void ResetForChartSwitch()
- private static void LogError(Exception error)
