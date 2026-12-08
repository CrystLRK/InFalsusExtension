# 普通正速 Hold 自有出力

> 源码：`InFalsusExtension/InFalsusChartExt/Features/TimingGroups/OrdinaryHoldVisualRuntime.cs`
> SHA256：`F7D1E4F17D3645E1813E408C3D46991241DB46F73F21A4410B93520467E93376`
> 代码行数：556

沿真实 Track.Update 已有回调，在原 _OnA 汇总及 _cZ 提交后使用实际Hold 活跃租约。限定 Steam 同代布局、当前编译和谱代、同池唯一原生 spawn Hold、同池唯一活动租约、非主组非零角及完整区间全段正向。只将租约产出的原 ABC 网格、材质、原淡化和裁切从原轨道基变换到组飞行轴，原判定和按住反馈使用原流程。

三个副本先准备，再切换同一目标渲染出力。下次 Track.Update 和换谱时恢复实际租约，切轨或谱代销毁自有输出。资源不可用时保留原呈现。原 native mesh、材质和池均只借用；中央、左、右每池至多一个呈现根。两侧各两份原引导副本保持其本地姿态，只跟随落点基准偏移。同池重叠和 Hold Alpha 仍待接入。
