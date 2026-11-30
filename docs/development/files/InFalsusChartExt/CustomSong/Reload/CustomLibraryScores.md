# CustomLibraryScores.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryScores.cs`
> SHA256：`075C47723705BD8EF9611C00F89EF9CA6ECE0F4EA1F13706D0042385940595FA`
> 代码行数：202

## 职责、所有权、数据流

仅为完整手动重载建立GameResultsV4.highscores独立候选字典；原history/songInfoMapping强根只读保护，不调用TryUpdate。构造核已有AOT键GameResultKey16字节/值GameResultV4 96字节/版本Int64及存储文档。按旧已安装runtime ID与精确BaseName确认自有键，非自有键值完整复制；自有当前最佳成绩同步到按pack/song/difficulty文档，删除曲目和历史难度记录保留。新代按逻辑键构造新runtime ID键与成绩，GameResultKey含引用只包装一次；GameResultV4经native size和sizeof均96验证后从一次拆箱的纯blittable值读取，写时仅装箱值体一次，不复制对象头/含引用结构。

Publish核results owner/旧字典/版本/持久文件摘要，替换字典、版本加一并发布自有成绩索引；Persist只允许菜单就绪后末尾持久化，成功即不可当未提交回滚。Restore对全写集/版本/索引均尝试恢复，再聚合错误，原文件在Persist前不改。history与songInfoMapping不写且核引用。Field/RequireSize/ReadUpdate/WriteUpdate/CheckOwner封装metadata和回读，错误传播到目标事务。

## 预算、验证和回退

实际字典条目和有界成绩文件副本在512MiB准入内预留，构造O(n)仅用户手动；不引入帧扫/全局方法补丁。T13/T14覆盖同ID重排、删除再加、两首不同成绩、官方原值、无历史重放、外部文件变更及逐写点失败恢复。真实IL2CPP与菜单事务仍待接/验证，不以构建代表实机。完整回退901daede/before与score_navigation_before；目前无部署/游戏/远程/真实存档改动。

空旧库且主/备份均不存在时，目标只读准备可返回空文档与MISSING身份；不在准备期创建文件，提交仍检查未被外部写入。非空旧库缺文件/仅有备份/坏文件继续拒绝，不静默修复或覆盖。覆盖T04空库→有库。

完整自查增加候选准备期间变更门禁：native reference写集在退役前/发布前校验原owner；DLC可用表、导航、highscores原字典版本也核同实例原位修改，拒绝覆盖最新官方状态。字典ReadEntries同时核首末Count/version；导航副本EstimatedBytes、实际四文字行数及授权表条目计入联合账本，再交给成绩预留，不再分别漏算并存副本。退役标志区分准备失败与已销毁旧运行纹理的恢复。T10/T13/T14/T15追加版本变化/联合超额。

故障自查：成绩按实际文件长度8倍+实际原生条目计入联合分配预留，不再固定96MiB；每次只读/提交都限制在已批准长度，外部变大在分配前拒绝。菜单请求即使尚未取得有效handle，已提交未收束也拒绝盲恢复二次加载；成功/失败回调明确loadFinished，根缺失场景仍按实际handle退役。真实原生/Unity待验。

恢复前核当前高分字典仍为本请求旧/新引用、版本仅本请求原值/加一且新字典版本未外改；若外部出现更新进度，拒绝覆写并明确需重启，而非盲回滚旧成绩。部分发布失败仍可恢复本请求已写部分。
