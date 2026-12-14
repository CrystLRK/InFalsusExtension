# CustomRating.cs

> 源码：`InFalsusChartExt/CustomSong/Scores/CustomRating.cs`
> SHA256：`ECC457512A0FEA0161039377ADF01CE610CBEC537E9681EC9AF0BD37063F1905`
> 代码行数：144

## 2026-12-14 自制评级

Record 按谱面版本取分数、Pace、Clear 独立最大值并原子替换。Snapshot 按已提交的曲库筛选并以固定 M 排前 30，仅结算和开榜访问文件。损坏拒写。

静态核对范围为四槽元数据、默认关闭与新手打收录的相关调用。无每帧整库排序，无原生历史回填。未运行游戏或打包器。
