# OwnedNativeValueCodec.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/OwnedNativeValueCodec.cs`
> SHA256：`7FF6C2773EE2540F137699BC5B776534C24013EBC02CDA7E1E20C1C72A0178FF`
> 代码行数：551

## 职责与复核范围

处理谱面容器、运行记录或视觉描述。按本次谱面生成数据，复核空记录、分数及编解码边界，切谱不得复用上次记录。

相关类型包括 OwnedNativeValueCodec, Note, Event, Chart, State, NativeValues。

复核入口包括 TryGetScaledPair, Rol, U32, U64, S32, PositiveGcd, Gen, Finalize, DeriveKey, DeriveKeyCore, FinalizeRecordState, PairLow, PairHigh, AdvanceNote, ScalePair, TryDecode, WriteU32, WriteU64, Build, MixProtection。
