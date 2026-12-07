# GroupPointFlight.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/VisualNotes/GroupPointFlight.cs`
> SHA256：`04CE07648BDBDB66592E70A6242D172A7981B378690E4189DA98A0F13CF04DD0`
> 代码行数：25

在现有 Mod 自绘离散点提交中，把有符号飞行距离绕当前物件的轨道局部落点先 X 后 Y 变换。不改承载判定的槽、物件本体朝向、scale、Z 裁切、透明度或对象状态。使用当前谱现有 TGA 组表，零角、缺组与距离零原样返回。

现有具名组 Tap 与纯视觉 Tap/Bomb 的中央和侧面分支共享该规则。无每帧分配或长期缓存，查询和三角计算仅在已有可见物件提交时执行；零深直接返回。离线分项核带正负来向、两轴、极端符号、零角和旧落点；GPU 结果待实际用户验收。
