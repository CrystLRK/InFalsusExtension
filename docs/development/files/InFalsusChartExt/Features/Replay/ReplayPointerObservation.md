# ReplayPointerObservation.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayPointerObservation.cs`
> SHA256：`9A8E767E3CA7CCFD46794120F412FB8A682CA4E4869C4EEC02E9CA6D828BEFFA`
> 代码行数：133

独立常收接收器跟在本局 GameScene 后面。使用同一虚槽传入的第三个向量横向分量，按原生输入事件的秒数观察每笔移动。不影响帧常规分派、原设备路径或菜单。注册确认并核对顺序，释放后原场景的常收项保留。
