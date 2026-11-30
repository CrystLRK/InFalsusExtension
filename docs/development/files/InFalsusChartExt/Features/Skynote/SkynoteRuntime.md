# SkynoteRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteRuntime.cs`
> SHA256：`9B4A08BA99271C433700DDBC197D4386BD5FF3D5F4B59BBFECB872922E4D2CF9`
> 代码行数：277

## 当前职责与入口（四项修复）

独立编译身份、side视图、原子绑定与既有精确50ms判定；源准入和ready状态分开。

入口：InstallOwnedSource、InstallParsedSource、BeginCompile、OnChartCompiled、RequireReady、AfterNativeJudge、ResetForChartSwitch。

## 状态、所有权和性能

foreign编译不Reset旧表；同player重编译序号立即使旧消费失效；全表/独占record通过才开启输入。无逐帧重绑/全谱扫描，切谱清理全部自有引用。

## 原生与测试边界

F02/T03-T06；47检查，旧生产在非零Memory index夹具明确失败。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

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

## 2026-11-30 四项修复实施

F02：源身份与独立compile序号准入，异谱回调不重置有效绑定；同指针重填失效，真实side视图/载体时间/单宽/唯一record完整校验，临时表通过后一次发布。输入与视觉仅已就绪消费，无逐帧重绑；自有源根至切谱退役，失败限次带差异。

## 2026-11-30 四项修复实施

F02自查：先完整验证所有side视图再发布只读载体视图，随后构建判定临时表。自有源的绑定失败仍保持正确载体隔离，已就绪表不半发布；开始/重开仍以RequireReady拒绝失败局。

## 2026-11-30 四项修复实施

F02自查：完整40字节record布局验证成功后才准许发布和输入；绑定失败每次明确编译一次记录，不被历史五条上限吞掉，运行时异常原有限次规则保持。

## 2026-11-30 四项修复实施

F02独立自查：不同Skynote还必须拥有不同record地址，防多个ID借同一判定槽；record索引64位计算。完整临时表提交和失败后下一局恢复保持。
