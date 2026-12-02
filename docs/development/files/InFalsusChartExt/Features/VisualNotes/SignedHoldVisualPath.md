# SignedHoldVisualPath.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/SignedHoldVisualPath.cs`
> SHA256：`6B3F3758C481AA42619636187F3B2D54A3FCB2207AD767188513E6DD2BE860DD`
> 代码行数：61


## 2026-12-02 持续数学与编辑链修订

职责：自有Hold路径的完整分段参数域。Arc是累计绝对段距，仅维持原生固定头/中/尾与UV尺寸；最终WarpDistance始终回到有符号W，不能用abs端点净长隐藏折返。ConsumedAt用authored时间，Bends仅符号改变，停速保留原短Hold头但生命周期按原时长结束。加载构建缓存，二分查询无分配，不写记录/原谱。测试净零折返/停速/跨速/负速及恒速原生坐标与UV。
