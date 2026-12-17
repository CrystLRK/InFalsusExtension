# VisualNoteDescriptor.cs

> 源码：`InFalsusChartExt/Core/ChartModel/VisualNoteDescriptor.cs`
> SHA256：`64497E3C14BED1980B7FEB51C08EEE65FD1F2642F27E7BB53197BE19B6F34648`
> 代码行数：99

## 职责与复核范围

处理谱面容器、运行记录或视觉描述。按本次谱面生成数据，复核空记录、分数及编解码边界，切谱不得复用上次记录。

相关类型包括 VisualNoteKind, VisualNoteLifetime, VisualNoteDescriptor。

复核入口包括 FromNative。
