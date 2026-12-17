# CustomRatingRun.cs

> 源码：`InFalsusChartExt/CustomSong/Scores/CustomRatingRun.cs`
> SHA256：`C9E2008F162CCDCB689ED75C000FB4290F294D76D749938FC337E45EC43E3193`
> 代码行数：137

## 2026-12-14 自制评级

Begin 校验自制档与实际载入身份，BeforeJudge 只在末尾用现有判断。ObserveFrameEnd 核对判定汇总和原结果归属，Finish 一次消费同代同档本局值，不读取历史。Cancel 丢弃资格。

静态核对范围为四槽元数据、默认关闭与新手打收录的相关调用。无每帧整库排序，无原生历史回填。未运行游戏或打包器。

## 2026-12-17 Steam 1.5 首轮

按新包装器映射判定时钟，读取秒值并保留调用方的毫秒换算，原有状态和退出清理不变。
