# ReplayPointerObservation.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayPointerObservation.cs`
> SHA256：`5523E429D218C9966BCB00BEA2B36201A9E8A7C5841B4DACB36937B4DC641C05`
> 代码行数：139

独立常收接收器跟在本局 GameScene 后面。使用同一虚槽传入的第三个向量横向分量，按原生输入事件的秒数观察每笔移动。不影响帧常规分派、原设备路径或菜单。注册确认并核对顺序，释放后原场景的常收项保留。

## 2026-12-14 字形及录制诊断

区分已有输入接收器挂接的来源、虚方法派发和次序失败。不增接收器，保留原释放逻辑。检查注册失败和重进。
