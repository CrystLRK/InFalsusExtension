# PracticeSkyInput.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeSkyInput.cs`
> SHA256：`F419C8943996A64B149D1533000F146F7E218E6440D71157F0D5E81BCAE50DFE`
> 代码行数：302

普通 SkyArea 在独立谱时查双边范围、逐节拍及失连延限；相同 authored group 且端点同刻的片段衔接状态。普通 Flick 消费私有鼠标／主触点的方向窗口与 50/100/200ms 等级候选。两者不接原 _VD 或全局轨面，按时间从候选表推进到活动集。

播放推进前借独立串口单取当前指针与设备时刻，半开段内按私有谱时生成反馈。方向窗口以设备毫秒计，不随倍速拉伸，换触点、暂停或新尝试归零。

扩展 Skynote 复用只含数值的原扩展 SkynoteJudgment，含 ±100ms 和实际宽度覆盖；活动组仅保未决目标。

BombArea 按普通天空作者形状和自有节拍取点，覆盖至当前记录为 BREAK，首次漏覆盖及其后为 EXACT，输出只进练习反馈。
