# OwnedFlickOpacity.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/OwnedFlickOpacity.cs`
> SHA256：`CC0E82076E3D8050D9D422002F5A701534F178B171CE3591DAE52D698109C8F1`
> 代码行数：118

## 2026-12-08 分组透明度

自有 Flick 提交原出场淡化后，调整背板、箭头和已有地影的最终透明度。一次绑定并重用临时属性块，不改共享材质或原池。普通自绘和纯视觉 Flick 共用此操作。
