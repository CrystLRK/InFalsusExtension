# ContinuousVisualPath.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/ContinuousVisualPath.cs`
> SHA256：`8318CE39C7796030005ED336B781206A2FAA3BFF31D837B92D0A78B17139667C`
> 代码行数：86


## 2026-12-02 持续数学与编辑链修订

纯数学对象分开持有authored毫秒、W采样、形状进度与全段极值。加载时合并原生5ms细分及所有速度事件断点，二分求裁切行并精确线性查询W；折返/净零端点仍保留中间跨度，停速不回退原始时间。ForGroup仅读当前独立时钟，不接触判定或原生对象。路径按谱代拥有并随代清理；每个持续对象最多131072细分，超额明确失败，无帧内临时集合。测试映射：四个Echoes跨速段、负速折返/净零、零速、同刻事件和极值可见性，双端同一数学合同。
