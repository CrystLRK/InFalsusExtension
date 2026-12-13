# VisualNoteRuntime.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/VisualNoteRuntime.cs`
> SHA256：`3961E6ED4E89C98DEB54FEC96438DF308E92EED5B2DDC66F92FFBC0C8603DAA7`
> 代码行数：588

## 2026-12-02 持续数学与编辑链修订

职责/本轮变化：自有视觉代次缓存增加Hold SignedHoldVisualPath，准入使用全路径内部W极值而非两个端点。单对象缓存异常隔离并有界日志，不带偏其余自有类型；切谱同时清路径/实例；旧距离比HoldTrimProgress退役。Create只将已缓存自有Hold交完整新复制体，普通原生Hold与共享速度/记录不变。对象字典/缓存以同一编译世代释放，不按谱名/note ID生产特判；查询无帧内全谱积分，路径只加载时生成。测试全窗/正负/零/净零折返、生命周期和暖分配。

已有视觉材质复制函数可跳过调用方持有的本体 renderer，供目标侧轨 Bomb 复制独立引导。常规调用沿原覆盖范围。

## 2026-12-10 回放定位与 SETCOLOR

暂退当前独立音符的可见对象，保留所属谱面和预建形状。

## 2026-12-13 HUD、自由地键和自动游玩

沿原地面平面换算自由中心与宽度，镜像绕中心翻转。仅对绑定的短键跟踪实际判定退场。
