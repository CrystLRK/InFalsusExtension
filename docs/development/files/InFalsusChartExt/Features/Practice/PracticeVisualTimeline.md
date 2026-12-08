# PracticeVisualTimeline.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeVisualTimeline.cs`
> SHA256：`EF1EC66B5A322181CE16E305F43F733E10FAC398E0F4341EFE18DBAB01E8B704`
> 代码行数：50

独立练习拥有一组按谱面 TRACK 积分的滚动曲线。每次尝试从当前私有 CustomSnapshotRoot 读取主组和具名组变速，使用当前制作链的 SpeedCurve 算法。主组预卷采用实际原生初速，具名组采用现有扩展预卷固定在组零时刻的规则。OffsetMs 取同组音符时刻与当前设备谱时之差，以便独立绘制按原速度处理停速和折返。它不读写正式 ChartExtState 或原 Track。

首次查询构造一个尝试的私有曲线，按分组与事件条数占用内存；之后位置查询按折点二分，稳态没有新的列表或材质。最终渲染对象、相机、投影以及实际画面仍待接入。
