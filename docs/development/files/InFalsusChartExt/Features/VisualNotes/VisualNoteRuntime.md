# VisualNoteRuntime.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/VisualNoteRuntime.cs`
> SHA256：`D6A30F8BD558AFFF9E8884FC07962ECAFB5488A79CCB8285B3FAE35B017DBEA3`
> 代码行数：525

## 2026-12-02 持续数学与编辑链修订

职责/本轮变化：自有视觉代次缓存增加Hold SignedHoldVisualPath，准入使用全路径内部W极值而非两个端点。单对象缓存异常隔离并有界日志，不带偏其余自有类型；切谱同时清路径/实例；旧距离比HoldTrimProgress退役。Create只将已缓存自有Hold交完整新复制体，普通原生Hold与共享速度/记录不变。对象字典/缓存以同一编译世代释放，不按谱名/note ID生产特判；查询无帧内全谱积分，路径只加载时生成。测试全窗/正负/零/净零折返、生命周期和暖分配。

已有视觉材质复制函数可跳过调用方持有的本体 renderer，供目标侧轨 Bomb 复制独立引导。常规调用沿原覆盖范围。

## 2026-12-10 回放定位与 SETCOLOR

暂退当前独立音符的可见对象，保留所属谱面和预建形状。
