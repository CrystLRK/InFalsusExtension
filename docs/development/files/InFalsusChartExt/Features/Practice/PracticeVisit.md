# PracticeVisit.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeVisit.cs`
> SHA256：`B58B500191B52DD2A7CB32D66E426E4276530AF49FDCEEF95A6D99AF2DD462D0`
> 代码行数：318

一次玩家选曲访问拥有私有场地、地面输入、结果及 FMOD 流。区间/进度/倍速在独立菜单操作，播放中的进度条拖动只改草稿、松手产生新尝试。到 B 停止并进入结束菜单，退出按音频、数据、输入租约顺序释放。失焦撤销拖动并暂停。当前消费范围只有普通地面 Tap。

输入按下、保持与松手掩码同含一帧；区间到达 B 禁止新按压。菜单标明当前已接普通 Tap 与 Hold。

PracticeVisit 实现共用访问合同，继续持有练习输入、画面与音频。
