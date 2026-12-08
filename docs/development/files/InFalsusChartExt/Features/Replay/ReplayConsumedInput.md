# ReplayConsumedInput.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayConsumedInput.cs`
> SHA256：`4D9E23B4FB83EECB16806616783D893F4D8AF8EFA723A0385B23832EB76D5448`
> 代码行数：75

回放载荷为小端 16 字节，依次为原消费时间 double、已映射按键槽或 Skynote 动作 int，以及指针横向输入或 Skynote 光标 float。逻辑谱时和同刻先后由外层轨迹保持。上下沿保留原消费时间，周期及由输入触发的判定推进也可保留该时间。指针事件按真实顺序先记其原判定推进及期间的 Skynote，再记实际进入横向累计的输入分量。`SegmentStart` 仍由载体处理，未用字段固定为零。

字段仅承载宿主已确认送抵实际消费者的值。未映射键可形成原判定推进，不能据此记按键边沿。Steam 同代 InputManager 将主触点移动归一化到鼠标位置分派，两者最终进入同一横向消费；触屏按键分派与扩展 Skynote 的 Mouse 采样是不同来源。天空动作只来自自有 Skynote 判定实际接收的光标和开关。现场触屏与其它设备行为、敏感度设置捕获、独立播放及跨帧率一致性仍待验证。该编码无设备/Unity 对象、地址或按帧分配。
