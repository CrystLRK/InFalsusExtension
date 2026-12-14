# ReplayPointerObservation.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayPointerObservation.cs`
> SHA256：`5046CB5E7BCD5DDCE29D0B90168E656BE7DB27488A2C32C9C52A3C9D4E96CAB2`
> 代码行数：143

独立常收接收器跟在本局 GameScene 后面。使用同一虚槽传入的第三个向量横向分量，按原生输入事件的秒数观察每笔移动。不影响帧常规分派、原设备路径或菜单。注册确认并核对顺序，释放后原场景的常收项保留。

## 2026-12-14 字形及录制诊断

区分已有输入接收器挂接的来源、虚方法派发和次序失败。不增接收器，保留原释放逻辑。检查注册失败和重进。

## 2026-12-14 本轮变更与验证

Melon 的 TryAttach 局部注册接收器，回放仍按原模态释放。验证进度拖动和退出。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0111`, `IfceLookup0114`, `IfceRef0243`, `IfceRef0286`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
