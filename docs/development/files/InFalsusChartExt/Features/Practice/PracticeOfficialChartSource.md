# PracticeOfficialChartSource.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeOfficialChartSource.cs`
> SHA256：6DC1D64F1D4A1021DCBDD5AAF45AFF7DB66E9EE251AA4B9D7FB2BBFF59F79ED24
> 代码行数：81

读取原版曲名对应的 .wav 描述符和实选槽 .spc。用原容器 mode 5 句柄、原 native Span 读取方法把谱复制进私有缓冲，finally 释放句柄。沿用 OwnedNativeValueCodec 私有解码，保留原始音符、BPM 和轨速事件。一次访问共享只读值记录，每次尝试创建新的自有状态和入口对象。缺键、坏长度或短读使来源准备失败。正式 _Gab 和 Track 不在此调用链。

实包谱面成员读取机械迁至共用资源入口。练习的音源、独立数据构建和退场合同保持。
