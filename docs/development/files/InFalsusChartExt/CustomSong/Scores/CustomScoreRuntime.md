# CustomScoreRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Scores/CustomScoreRuntime.cs`
> SHA256：`ADD913D1A071D6C5D80AAB85E2EC02C0F9A968555D6D999A677363C8D1CD5091`
> 代码行数：451

CustomScoreRuntime拥有逻辑成绩文档、按pack/song/difficulty的EntriesByKey及运行ID索引。Initialize加载独立成绩文件、TryApplyPending等待原成绩表，普通启动沿原TryUpdate；Tick仅等待状态重试。CaptureFinalResult排除Auto、取得最佳成绩、合并并保存，错误阻断后续写入以保护文件；Reset清会话引用。LogRecordProbe是此前既有只读结果诊断，当前不扩大清理范围。

新增ReloadBinding保存document/index/pending/重试和状态；要求ready且无写失败，空旧库例外。构造新索引后Publish只换document/index并ready，禁止调用Initialize/TryUpdate，刷新不追加history。Restore精确恢复原文档/索引和全部标志；删除曲目记录由候选文档保留。文件只由外层就绪提交，失败传播目标事务。T13/T14覆盖同ID重排/删除再加/存储变更及回滚。无新帧任务；原版成绩方法不改，真实IL2CPP待验，完整回退901daede/before。

## 2026-12-14 性能优化收尾

LogRecordProbe 仍统计全部物件、判定、未判和已判非 Shiny。只有未完成判定输出明细，沿用最多 80 条，正常 Miss 不再刷屏。验证总量与混合未判记录。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0012`, `IfceRef0021`, `IfceRef0024`, `IfceRef0028`, `IfceRef0047`, `IfceRef0222`, `IfceRef0223`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
