# PracticeAudioPlayback.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeAudioPlayback.cs`
> SHA256：`9A84DA7E7BE6AD50C3D2FFBD30C075DA4F52FCA3FE097BCF70ABA52934905AD5`
> 代码行数：220

## 职责与入口

由自有 PracticeSession 在提交一次练习尝试时构造。外层提供本局 Mixer、只读 BGM 路径、AUDIOOFFSET 和当前音高补偿链的实测延迟。组件独占一个与主组相连的 ChannelGroup、流式 Sound、Channel 和可选的 PitchShift。以私有父组采样钟规划区间，把变速后的频率与倒数音高补偿作为一对应用。章时间为选择提交时刻，源文件时间扣去 AUDIOOFFSET。音频尚未开始或已超源时长的选段由组时钟继续推进。

试听成品、正式 GameScene、原计分和原 BGM 控制器均无调用。当前用同代 FMOD 真实动态库和双加载器成品做离线连接验证。正式选曲入口、独立练习宿主还需接上真实暂停交互、音量设置与设备参数。真实暂停/恢复可经会话同一次尝试冻结并新建音频。

## 生命周期与性能

先准备独立对象，再将其交给成功提交的尝试。失败释放本次的全部句柄，并保留上一次活跃尝试。切段或退出按声道内 DSP、声道、DSP、Sound、私有组顺序拆卸。不会停止、销毁或更新借用的 System。范围终点已先由 FMOD 调度停播，练习宿主每次读取设备时钟，收到终点时释放资源并请求弹菜单。只打开一个流式解码声道用于已启动尝试，换段短时间可同时准备两个组；帧查询无需分配。
