# ReplayInputLease.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayInputLease.cs`
> SHA256：`90A5990222075EFAEA4BA232E827E2A5270CFB672928003BD924370222305058`
> 代码行数：107

## 回放与设置输入（2026-12-10）

独立模态输入接收者。回放库核音符设置所有者，观看仅接受已停原 GameScene 的同时栈顶是 Core 或 InputManager。退出时只释放自己的原生栈项。

## 2026-12-10 回放定位与 SETCOLOR

原输入租约可在重载时转到常驻 Core，等待另一实际 GameScene 完成绑定。
