# CustomChartCompiler.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/CustomChartCompiler.cs`
> SHA256：`8DB35F82975E6CABBEDA9B975C23A2767C59567096E519DDD6A22905989E859F`
> 代码行数：957

## Skynote 当前实现（2026-11-29）

Skynote入口/计划提取、原生分区和启动冻结的完整接入。新标记优先保留供独立Plan严格验证；混合Bomb+Skynote标记不能先被旧Bomb剥位后伪装合法，须拒绝，避免两判定所有者分享记录。新音符天空几何独立保存，正常载体固定lane1/width1，noinput/noclip无原生记录；分区映射与组起点完整，启动图与每局实例转交计划。编译后跳过普通GroupedSlots/AutoplayDues并绑定目标运行体。普通无新标记路径保持。测试为源码真实编译/非法混合标记/单记录/快照/三首计数及双loader。

## 类型、方法与配置入口

- 第7行：`internal sealed class CustomCompiledChart`
- 第13行：`internal CustomCompiledChart(CustomCompileState state, ChartIngressResult ingress, byte[] encoded, List<long> negativeSkyIds)`
- 第16行：`internal sealed class CustomChartCompiler`
- 第19行：`internal CustomChartCompiler(CustomCompilePolicy policy) { _policy = policy ?? throw new ArgumentNullException(nameof(policy)); }`
- 第22行：`internal CustomCompiledChart Compile(byte[] data, string key)`
- 第696行：`private void NormalizeGlobalNegativeBpm(`
- 第775行：`private void CaptureGlobalSpeedEvents(`
- 第798行：`private int CompareTimeAndOrder(`
- 第805行：`private int CompareTimeAndOrder(`
- 第812行：`private int CompareTimeAndOrder(`
- 第819行：`private int CompareTimeAndOrder(`
- 第826行：`private int CompareTimeAndOrder(`
- 第833行：`private int CompareTimeAndOrder(`
- 第840行：`private int CompareTimeAndOrder(`
- 第847行：`private float ReadLineFraction(`
- 第857行：`private List<long> AddNegativeSkyVisuals(`
- 第891行：`private bool HasNegativeSpeed(`
- 第936行：`private int CompareTimeAndOrder(`
- 第943行：`private int CompareTimeAndOrder(`
