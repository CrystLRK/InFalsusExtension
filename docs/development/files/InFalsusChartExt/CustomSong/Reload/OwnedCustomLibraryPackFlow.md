# OwnedCustomLibraryPackFlow.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/OwnedCustomLibraryPackFlow.cs`
> SHA256：`DE18C6AF99D51C7517FF085962ECA3AEC600E08D0F980DE9549AB0327DCDAB1F`
> 代码行数：54

完整复制实际pack按钮_ic(true)→_QN与_Lc动画，四浮动位置/旋转Tween参数及动画完成后DisableInputEvents恢复；只由本次重载新目标调用，不Hook普通按钮/改教程。真实_Lc全文199行与current dump参照，不直接调用原协程代替复制体。运行IEnumerator由专属菜单体逐帧推进，等待真实Animator完成，不固定秒数当ready。Tween泛型为现有AOT实例；尚待核实际参数封送和双loader构建，不当画面通过。T01/T13/T16验证输入归属/错误目标与恢复。无逐帧分配以外新扫描，四Tween仅切页一次，before/901daede完整回退。
