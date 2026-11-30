# CustomLibraryNavigation.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/CustomLibraryNavigation.cs`
> SHA256：`007B7EC1CF164300D6F45DC454242965B747B1313101D0D8DF7A4471F24A19F3`
> 代码行数：160

仅为手动重载重新绑定GeneralSaveState的LastSelectedPackId和PackIdToSelectedSongId；读取真实metadata和已有封闭原生值字典，不调用缺键会写入的导航getter。构造复制非旧custom项，custom包/歌按已安装逻辑ID映射新runtime ID，删除项采用原版Invalid。保存旧两字段强根，不冻结其它一般存档。Publish验证save owner/两字段未变，以新读取GeneralSaveState盒写两项后写回，保留官方最新无关字段；Restore重新读取当前值再只还原两项，故不回滚教程、DLC、角色或设置。

原生字段/ushort大小和ID class严格检查，单次拆箱；错误传播事务，不吞恢复失败。复制前计入512MiB综合预算，手动O(n)，无帧扫描。T13/T14覆盖保存所有者变更、同ID重排、删除/空库和写失败回滚；真实IL2CPP待用户验证。完整回退901daede/before；目前未接生产发布，不改实际存档/游戏。

完整自查增加候选准备期间变更门禁：native reference写集在退役前/发布前校验原owner；DLC可用表、导航、highscores原字典版本也核同实例原位修改，拒绝覆盖最新官方状态。字典ReadEntries同时核首末Count/version；导航副本EstimatedBytes、实际四文字行数及授权表条目计入联合账本，再交给成绩预留，不再分别漏算并存副本。退役标志区分准备失败与已销毁旧运行纹理的恢复。T10/T13/T14/T15追加版本变化/联合超额。
