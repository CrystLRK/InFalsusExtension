# OwnedRehearsalAudio.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Audio/OwnedRehearsalAudio.cs`
> SHA256：`33209B82116306C4D32D8237E07EC14C14AFC5D69C8B717FE65F4CFF80E22FE9`
> 代码行数：176

自制重演请求并行持有当前片头的音轨准备结果。后台持快照租约，主线程读取游戏 FMOD System 与片头音量组并创建独立音轨。首帧以视频时间定位起播，退出及跳过先停 Channel 再释放 Sound。
