# Icp1Codec.cs

> 源码：`InFalsusChartExt/Core/ChartFormat/Icp1Codec.cs`
> SHA256：`14C598A1C211C3119716E5DDE13723BA3BEA82A26CC2F94099273C48FD44D516`
> 代码行数：449

## 职责与复核范围

处理谱面容器、运行记录或视觉描述。按本次谱面生成数据，复核空记录、分数及编解码边界，切谱不得复用上次记录。

相关类型包括 Icp1Codec, Note, Event, Chart, State。

复核入口包括 TryGetScaledPair, Rol, U32, U64, S32, PositiveGcd, Gen, Finalize, DeriveKey, DeriveKeyCore, FinalizeRecordState, PairLow, PairHigh, AdvanceNote, ScalePair, TryDecode, WriteU32, WriteU64。
