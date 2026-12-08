# ReplayConsumedInput.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayConsumedInput.cs`
> SHA256：`CDDA17F6FA35FD23E0D47E392EC6E86781AB8BB1AE6E14A6B6EDADEF0EB12B1D`
> 代码行数：90

回放载荷为小端 16 字节，依次为原消费时间 double、已映射按键槽或 Skynote 动作 int，以及指针横向输入或 Skynote 光标 float。逻辑谱时和同刻先后由外层轨迹保持。上下沿保留原消费时间，周期及由输入触发的判定推进也可保留该时间。指针事件按真实顺序先记其原判定推进及期间的 Skynote，再记实际进入横向累计的输入分量。`SegmentStart` 仍由载体处理，未用字段固定为零。

字段仅承载宿主已确认送抵实际消费者的值。未映射键可形成原判定推进，不能据此记按键边沿。Steam 同代 InputManager 将主触点移动归一化到鼠标位置分派，两者最终进入同一横向消费；触屏按键分派与扩展 Skynote 的 Mouse 采样是不同来源。天空动作只来自自有 Skynote 判定实际接收的光标和开关。现场触屏与其它设备行为、敏感度设置捕获、独立播放及跨帧率一致性仍待验证。该编码无设备/Unity 对象、地址或按帧分配。

普通地面载荷保存六槽原输入时间和每次判定的四组六位集合，分别是按下、按住、前已消费、后已消费。每组判定保留原独立输入时钟。
