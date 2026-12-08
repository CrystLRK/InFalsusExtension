# PracticeVisit.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeVisit.cs`
> SHA256：`9F78A145247031D62DFEC10A0F5576E277AF9D92CACCBC261D4CB255E231BFB4`
> 代码行数：315

一次玩家选曲访问拥有私有场地、地面输入、结果及 FMOD 流。区间/进度/倍速在独立菜单操作，播放中的进度条拖动只改草稿、松手产生新尝试。到 B 停止并进入结束菜单，退出按音频、数据、输入租约顺序释放。失焦撤销拖动并暂停。当前消费范围只有普通地面 Tap。
