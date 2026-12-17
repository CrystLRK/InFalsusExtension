# ReplayInputLease.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayInputLease.cs`
> SHA256：`2C1F05847FA882810435D4A23F9AD3D663BC75DE7DC27D0F8DEA0E12BD94188F`
> 代码行数：129

## 回放与设置输入（2026-12-10）

独立模态输入接收者。回放库核音符设置所有者，观看仅接受已停原 GameScene 的同时栈顶是 Core 或 InputManager。退出时只释放自己的原生栈项。

## 2026-12-10 回放定位与 SETCOLOR

原输入租约可在重载时转到常驻 Core，等待另一实际 GameScene 完成绑定。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0034`, `IfceRef0084`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

按新判定、输入栈或场景层接口编译，未核实的设置与回放入口保持关闭。不得以绑定检查替代练习和回放实机验收。
