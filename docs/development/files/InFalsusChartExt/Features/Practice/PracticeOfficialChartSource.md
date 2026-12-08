# PracticeOfficialChartSource.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeOfficialChartSource.cs`
> SHA256：96B89B675953D03615DC149EADA2EDF7EE4AED67880B67AAC73889A3B1FFAF374
> 代码行数：136

读取原版曲名对应的 .wav 描述符和实选槽 .spc。用原容器 mode 5 句柄、原 native Span 读取方法把谱复制进私有缓冲，finally 释放句柄。沿用 OwnedNativeValueCodec 私有解码，保留原始音符、BPM 和轨速事件。一次访问共享只读值记录，每次尝试创建新的自有状态和入口对象。缺键、坏长度或短读使来源准备失败。正式 _Gab 和 Track 不在此调用链。
