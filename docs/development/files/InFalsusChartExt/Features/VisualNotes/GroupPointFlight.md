# GroupPointFlight.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/VisualNotes/GroupPointFlight.cs`
> SHA256：`8426CF0D69FBBD562E453EA4791DD5120762CD5E92218C7DFEB39A50294D2617`
> 代码行数：44

在现有 Mod 自绘离散点提交中，把有符号飞行距离绕当前物件的轨道局部落点先 X 后 Y 变换。不改承载判定的槽、物件本体朝向、scale、Z 裁切、透明度或对象状态。使用当前谱现有 TGA 组表，零角、缺组与距离零原样返回。

现有具名组 Tap 与纯视觉 Tap/Bomb 的中央和侧面分支共享该规则。无每帧分配或长期缓存，查询和三角计算仅在已有可见物件提交时执行；零深直接返回。离线分项核带正负来向、两轴、极端符号、零角和旧落点；GPU 结果待实际用户验收。

向 Line 的自有连续体提供当前组预计算的轨道局部飞行轴。离散调用继续用 Apply 处理绝对落点；连续体复用同一轴累计每采样的纵向增量，缺角或零角无变更。
