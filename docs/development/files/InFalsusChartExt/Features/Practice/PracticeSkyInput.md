# PracticeSkyInput.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeSkyInput.cs`
> SHA256：`25A7D69C04237F164FAB45E0CB7CE1EF3DC3EC66FCC4B5E51066FC2288C7FB2D`
> 代码行数：245

普通 SkyArea 在独立谱时查双边范围、逐节拍及失连延限；相同 authored group 且端点同刻的片段衔接状态。普通 Flick 消费私有鼠标／主触点的方向窗口与 50/100/200ms 等级候选。两者不接原 _VD 或全局轨面，按时间从候选表推进到活动集。

播放推进前借独立串口单取当前指针与设备时刻，半开段内按私有谱时生成反馈。方向窗口以设备毫秒计，不随倍速拉伸，换触点、暂停或新尝试归零。
