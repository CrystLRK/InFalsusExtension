# PracticeChartRun.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeChartRun.cs`
> SHA256：1183BF7557A10A6B67AC72DC648DED2C6629B7D935C0224B4BA719F19A13082A8
> 代码行数：82

接收自制或原曲 ChartSource。打开时用真实源时长和谱面时间边界给出练习范围。每次尝试先建立新谱面与消费者准备，随后以该源和尝试的音频偏移准备私有流及谱时。准备失败保留旧尝试。关闭时先停止会话音频，再释放曲源。
