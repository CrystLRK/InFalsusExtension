# CopiedHoldLayout.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/CopiedHoldLayout.cs`
> SHA256：`839105D5925513433AFA90C95D71333A3B76448CF487015290C268B2C312982F`
> 代码行数：87


## 2026-12-02 持续数学与编辑链修订

职责：当前同源HoldNoteV2._cZ全段布局/UV状态复制体，包含短头、头部/中段/尾部各裁切分支和原特殊remaining运算，不修改原类/对象池。初始化参数来自实际三类prefab顶点/UV；SetVisual只由独立Hold调用，Held材质输出原_ModulateProgress/_Held。固定值类型状态，无Unity/原生访问或帧分配。来源为5FC8A0完整609条、5FC390/5FC190和当前stringliteral；测试逐分支对照实际证据/原复制参考。
