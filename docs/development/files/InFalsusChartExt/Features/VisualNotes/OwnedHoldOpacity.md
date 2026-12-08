# OwnedHoldOpacity.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/OwnedHoldOpacity.cs`
> SHA256：`CB586787DF0B903FB3BE8F389867432E6FC31E3A8B40871E6D5CF1AD1759BFDC`
> 代码行数：210

## 2026-12-08 分组透明度

普通 Hold 使用已经生成的三片副本与引导属性块，区间 Hold 和纯视觉 Hold 在既有网格提交后使用自有材质。原绘制程序保留输入、原贴图和按住效果，末端乘 Alpha。各条轨迹沿其既有位置代码，三片材质和引导按可见副本持有，稳定值避免重复写自有材质。Steam 版本、D3D11 和材质合同不符不换画面。资源 SHA256 见索引。
