# 普通中央正速 Hold 自有出力

> 源码：`InFalsusExtension/InFalsusChartExt/Features/TimingGroups/OrdinaryCentralHoldVisualRuntime.cs`
> SHA256：`043DB21EF8A2EA2B52E391BC07C2711645B0BBF60ED52C15C1D33E71BE9E3FFB`
> 代码行数：460

沿真实 Track.Update 已有回调，在原 _OnA 汇总及 _cZ 提交后使用实际中央 Hold 活跃租约。限定 Steam 同代布局、当前编译和谱代、唯一原生 spawn Hold、唯一中央活动租约、非主组非零角及完整区间全段正向。只将租约产出的原 ABC 网格、材质、原淡化和裁切从原轨道基变换到组飞行轴，原判定和按住反馈使用原流程。

三个副本先准备，再切换同一目标渲染出力。下次 Track.Update 和换谱时恢复实际租约，切轨或谱代销毁自有输出。资源不可用时保留原呈现。原 native mesh、材质和池均只借用；每轨至多一个呈现根和三片 renderer。首批范围仅无其它活跃 Hold 的中央场面，侧轨、重叠及 Hold Alpha 仍待接入。
