# SkynotePlan.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynotePlan.cs`
> SHA256：`A2004DD1BCF994C64342A0C09C7DD3A2E6E09A9265E6BCBF593412201C84E8CC`
> 代码行数：97

## Skynote 当前实现（2026-11-29）

Skynote自有目标完整计划/判定流程。真实OwnedNativeValueCodec按first+width-1确定laneLast，因此单轨载体明确lane1/width1，四分数均1/4；视觉几何已提前独立保存。运行体验证ID/type1/单记录/owner，Flick完整状态机+独立PEA队列；位置在写final之前计算，入队返回失败或异常都回滚本次grade/final。noinput/noclip无原生记录，普通Auto队列排除新目标。测试要求编译后LaneFirst==LaneLast==1、快照多局独立、原生呈现失败回滚。

## 类型、方法与配置入口

- 第7行：`internal sealed class SkynoteDescriptor`
- 第20行：`internal sealed class SkynotePlan`
- 第23行：`internal readonly List<SkynoteDescriptor> Notes = new();`
- 第24行：`internal readonly HashSet<long> NativeIds = new();`
- 第26行：`internal static bool IsCarrier(Icp1Codec.Note note)`
- 第29行：`internal static SkynotePlan Extract(IReadOnlyList<Icp1Codec.Note> notes,`
- 第60行：`internal void BindAndPrepareNative(IReadOnlyList<Icp1Codec.Note> notes,`

## 2026-11-30 本轮变更

新增HeightFlag=0x08000000与VisualY，严格区分平面/3D分数布局，保留Bind单Tap剥离标记、计分/判定不变；读取高度不进入鼠标纵向判定。独立carrier无原版侵入，准备一次提取，待2D/3D/错旗/绑定测试。

## 2026-11-30 本轮变更

交付前按仓库文本合同规范化换行并重新绑定源码SHA/行数，逻辑不变；此前各项结论保留，待最终构建与冻结输入核对。
