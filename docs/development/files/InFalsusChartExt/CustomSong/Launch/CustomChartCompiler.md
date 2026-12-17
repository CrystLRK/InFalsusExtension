# CustomChartCompiler.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/CustomChartCompiler.cs`
> SHA256：`47B1F8C8C0F1C83092D6CDD9A6AF08F516DB24323BB2ED4FDA8485E6438C1705`
> 代码行数：1066

## 1.0.0 SCN mode 6

扫描自制谱载体时将普通 SCREEN、异象 SCREEN 与显式空声明区分。真实 mode 6 验原 SCREEN 的目录、操作、参数和可表示时间，再归一为 mode 3，保留时间、过渡和作者源序。拒绝 mode 3/6 混用、空声明重复、空声明与真实事件共存及损坏载荷。空声明不入任何事件或原生载荷。仅声明的原生自制谱走已有 NativeOnly，压缩封包 index，保留非载体顺序和组数据。特殊语义随 CustomCompiledChart.AnomalyOnlyScreen 返回，既有 mode 5 和普通 mode 3 合同保持。

## 2026-12-01 当前三项统一修订

NativeOnly完成Sky运行别名后、真实扩展输出在最终Encode前调用OwnedHoldRuntimeGroups.Apply。只变自有运行载荷冲突普通Hold组，强制编码条件同时包括holdGroups>0，避免仅Hold无Sky的变化漏编码。源字节/快照来源保持；原生记录/时长不写。全局fallback无真实扩展仍返回旧data，不借该分支影响普通谱。

以下旧窗口/旧入口细节仅作历史，当前以本节为准。


## Skynote 当前实现（2026-11-29）

Skynote入口/计划提取、原生分区和启动冻结的完整接入。新标记优先保留供独立Plan严格验证；混合Bomb+Skynote标记不能先被旧Bomb剥位后伪装合法，须拒绝，避免两判定所有者分享记录。新音符天空几何独立保存，正常载体固定lane1/width1，noinput/noclip无原生记录；分区映射与组起点完整，启动图与每局实例转交计划。编译后跳过普通GroupedSlots/AutoplayDues并绑定目标运行体。普通无新标记路径保持。测试为源码真实编译/非法混合标记/单记录/快照/三首计数及双loader。

## 类型、方法与配置入口

- 第7行：`internal sealed class CustomCompiledChart`
- 第14行：`internal CustomCompiledChart(CustomCompileState state,`
- 第21行：`internal sealed class CustomChartCompiler`
- 第25行：`internal CustomChartCompiler(CustomCompilePolicy policy)`
- 第28行：`internal CustomCompiledChart Compile(byte[] data, string key)`
- 第789行：`private void NormalizeGlobalNegativeBpm(`
- 第868行：`private void CaptureGlobalSpeedEvents(`
- 第891行：`private int CompareTimeAndOrder(`
- 第898行：`private int CompareTimeAndOrder(`
- 第905行：`private int CompareTimeAndOrder(`
- 第912行：`private int CompareTimeAndOrder(`
- 第919行：`private int CompareTimeAndOrder(`
- 第926行：`private int CompareTimeAndOrder(`
- 第933行：`private int CompareTimeAndOrder(`
- 第940行：`private float ReadLineFraction(`
- 第950行：`private List<long> AddNegativeSkyVisuals(`
- 第984行：`private bool HasNegativeSpeed(`
- 第1029行：`private int CompareTimeAndOrder(`
- 第1036行：`private int CompareTimeAndOrder(`

## 1.0.0 分组透明度

Validates SCN 5 against the restored ICP1 pairs and collects it in the custom snapshot event list. A malformed record is rejected before publication.

自制谱编译仅剔除目标组不合法的 HIDEGROUP 和 Alpha 载体，生成隐藏目标索引时只收合法非主组。过滤记录不成为原生音符；非组模式照旧。

## 2026-12-10 回放定位与 SETCOLOR

自制谱编译时把 COL 元数据解码并保留源顺序，运行时可按默认色和正时间色查找。

## 2026-12-13 HUD、自由地键和自动游玩

自制谱扫描识别自由键与 HUD。入分区前计算覆盖，迁移后绑定视觉及 ID。保留原快照字段，纯自由谱也走扩展入口。

## 2026-12-13 启动立绘、时间组和连续渲染

自制 TGA 第三、四对分别读取 noshadow、ignoremirror，旧值零。

## 2026-12-14 本轮变更与验证

Compile 复用 FreeGround.Prepare，交给原分流与 Bind。测试对比完全越界、普通键和纯视觉组的 NativeChart 数量。

## 2026-12-17 天空区、Line 和 SHOWTEXT

负流速 AddNegativeSkyVisuals 先从保留的音符生成独立描述符，随后分配原生运行组别名，保留作者色组。验证折返、全负速、重试及原生载体一致。
