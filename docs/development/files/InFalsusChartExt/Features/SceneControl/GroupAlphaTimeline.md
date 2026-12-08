# GroupAlphaTimeline.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SceneControl/GroupAlphaTimeline.cs`
> SHA256：`BFC12F34E7FAE2E6870E9B133DC3D44A8ED1820A70ADC8C49DAE908EE4F28CD2`
> 代码行数：67

组透明度的每谱独立时间线。输入为已解析的数字逻辑组（0 是主组）、作者整毫秒、过渡时长、目标字节和源序。同刻后续事件从前一事件在该时刻的实际值继续。组内按时刻二分，缺省为 1，无可变取样游标或 Unity 依赖。一次构建排序并持有每事件一段，查询只读无分配。

本批覆盖纯时间线测试。封包、状态发布和最终合成分别接入，原轨道透明、hidegroup、配色和判定继续由各自所有者处理。

## 1.0.0 分组透明度

Reads bounded SCN 5 fields using restored scaled pairs. Builds a chart-owned index only for group alpha events, shared by the two existing extension compile paths.
