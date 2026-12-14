# PracticeOfficialChartSource.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeOfficialChartSource.cs`
> SHA256：`9AD117A6A3515313BF7CD9E45F1743663305664EAC3B1105F6B349A919A13928`4
> 代码行数：81

读取原版曲名对应的 .wav 描述符和实选槽 .spc。用原容器 mode 5 句柄、原 native Span 读取方法把谱复制进私有缓冲，finally 释放句柄。沿用 OwnedNativeValueCodec 私有解码，保留原始音符、BPM 和轨速事件。一次访问共享只读值记录，每次尝试创建新的自有状态和入口对象。缺键、坏长度或短读使来源准备失败。正式 _Gab 和 Track 不在此调用链。

实包谱面成员读取机械迁至共用资源入口。练习的音源、独立数据构建和退场合同保持。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0004`, `IfceRef0005`, `IfceRef0014`, `IfceRef0015`, `IfceRef0016`, `IfceRef0323`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
