# ReplayPointerObservation.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayPointerObservation.cs`
> SHA256：`A4AFE6D03A7B4196D4D157F33EE04EAF679728EEABB5A0C689980B670B869010`
> 代码行数：143

独立常收接收器跟在本局 GameScene 后面。使用同一虚槽传入的第三个向量横向分量，按原生输入事件的秒数观察每笔移动。不影响帧常规分派、原设备路径或菜单。注册确认并核对顺序，释放后原场景的常收项保留。

## 2026-12-14 字形及录制诊断

区分已有输入接收器挂接的来源、虚方法派发和次序失败。不增接收器，保留原释放逻辑。检查注册失败和重进。

## 2026-12-14 本轮变更与验证

Melon 的 TryAttach 局部注册接收器，回放仍按原模态释放。验证进度拖动和退出。
