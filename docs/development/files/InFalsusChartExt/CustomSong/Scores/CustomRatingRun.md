# CustomRatingRun.cs

> 源码：`InFalsusChartExt/CustomSong/Scores/CustomRatingRun.cs`
> SHA256：`25ACCD8359CF683E3F8A0EA6C7B3BFD74BF979C03EF3BE30DE70E348C219C610`
> 代码行数：133

## 2026-12-14 自制评级

Begin 校验自制档与实际载入身份，BeforeJudge 只在末尾用现有判断。ObserveFrameEnd 核对判定汇总和原结果归属，Finish 一次消费同代同档本局值，不读取历史。Cancel 丢弃资格。

静态核对范围为四槽元数据、默认关闭与新手打收录的相关调用。无每帧整库排序，无原生历史回填。未运行游戏或打包器。
