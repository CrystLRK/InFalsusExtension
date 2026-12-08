# PracticeGroundInput.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeGroundInput.cs`
> SHA256：`84113ED1A732FC4BA1DFB3A20E66F51B39A621F9C315E22824B1DDCD87928337`
> 代码行数：82

每次练习重建时从私有谱面收集普通地面 Tap，按侧轨、谱时和同刻源序排序。每帧只到可达窗口，输入沿位掩码支持同时按下，消费一次后从当前帧有效集合移除。结果列表归独占调用者，源谱和正式判定器保持只读。
