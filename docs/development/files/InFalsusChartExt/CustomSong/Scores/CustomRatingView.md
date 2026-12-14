# CustomRatingView.cs

> 源码：`InFalsusChartExt/CustomSong/Scores/CustomRatingView.cs`
> SHA256：`7F8371B46E99F98C8975E793E3022528DF442BE402BCF4CCF53F7349B3ED1332`
> 代码行数：134

## 2026-12-14 自制评级

持有当前页 Canvas 和最多 30 条记录，打开或曲库变更时重读，换页重填已有文本，Dispose 释放，输入由原库弹层管理。

静态核对范围为四槽元数据、默认关闭与新手打收录的相关调用。无每帧整库排序，无原生历史回填。未运行游戏或打包器。
