# SkynoteRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteRuntime.cs`
> SHA256：`09BBF43CF5E69BA6C8BF68B017760D21D1E44BD917EDACE4D71116D105BE908B`
> 代码行数：191

## 当前职责与数据流

每局绑定唯一单Tap原生记录，判定活动窗口从前50ms进入。使用now-noteTime，Auto取0ms目标样本；记录与呈现成功入队后才Consumed和Done，失败还原记录。grade6成功用真实LaneFirst发Tap音效。输入/同押/暂停、组时钟与每局所有权保持；切谱撤销原订阅并清理列表，无逐帧全谱扫描。

## 验证与范围

本轮三项统一整改已开工；上述为实现状态，离线与双加载器验证待完成，不代表实机通过。回退原dev901daede及backups/unified_hotreload_skynote_linkplay_20261129。测试计划见统一定稿与Skynote J01—J05/A01—A02。

## 成员入口

- 第9行：`internal static class SkynoteRuntime`
- 第11行：`private sealed class Binding`
- 第14行：`internal int Side;`
- 第15行：`internal int Position;`
- 第16行：`internal bool Done;`
- 第19行：`private static SkynotePlan _plan;`
- 第20行：`private static IntPtr _owner;`
- 第21行：`private static readonly Dictionary<long, Binding> Bindings = new();`
- 第22行：`private static readonly List<Binding> Due = new();`
- 第23行：`private static readonly List<Binding> Active = new();`
- 第24行：`private static int _cursor;`
- 第25行：`private static int _errors;`
- 第26行：`private static bool _failed;`
- 第27行：`private static double _lastNow = double.NaN;`
- 第29行：`internal static SkynotePlan CurrentPlan => ChartRuntimeContext.IsActive`
- 第31行：`internal static bool IsManaged(long id) => CurrentPlan?.NativeIds.Contains(id) == true;`
- 第32行：`internal static bool IsSettled(long id) => Bindings.TryGetValue(id, out var binding) && binding.Done;`
- 第34行：`internal static void OnChartCompiled(Il2Cppifapp.Game.LogicalNotePlayer player)`
- 第86行：`internal static unsafe void AfterNativeJudge(Il2Cpp_E._VD judge)`
- 第179行：`internal static void ResetForChartSwitch()`
- 第186行：`private static void LogError(Exception error)`
