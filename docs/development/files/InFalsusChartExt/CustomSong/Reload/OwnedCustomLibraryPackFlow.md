# OwnedCustomLibraryPackFlow.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/OwnedCustomLibraryPackFlow.cs`
> SHA256：`E5B2FC78F5F63713256B4F2E031A4BC3F294047F922DA0F5E58510471551BCBD`
> 代码行数：54

完整复制实际pack按钮_ic(true)→_QN与_Lc动画，四浮动位置/旋转Tween参数及动画完成后DisableInputEvents恢复；只由本次重载新目标调用，不Hook普通按钮/改教程。真实_Lc全文199行与current dump参照，不直接调用原协程代替复制体。运行IEnumerator由专属菜单体逐帧推进，等待真实Animator完成，不固定秒数当ready。Tween泛型为现有AOT实例；尚待核实际参数封送和双loader构建，不当画面通过。T01/T13/T16验证输入归属/错误目标与恢复。无逐帧分配以外新扫描，四Tween仅切页一次，before/901daede完整回退。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0084`, `IfceRef0140`, `IfceRef0144`, `IfceRef0210`, `IfceRef0211`, `IfceRef0212`, `IfceRef0213`, `IfceRef0214`, `IfceRef0215`, `IfceRef0216`, `IfceRef0217`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
