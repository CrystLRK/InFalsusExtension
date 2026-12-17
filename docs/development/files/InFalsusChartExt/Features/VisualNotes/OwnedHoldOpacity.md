# OwnedHoldOpacity.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/OwnedHoldOpacity.cs`
> SHA256：`E9811AC3DAF2AC871E535A13AC262BBADF8F3C88EC3BD37F673202F81AFF0676`
> 代码行数：209

## 2026-12-08 分组透明度

普通 Hold 使用已经生成的三片副本与引导属性块，区间 Hold 和纯视觉 Hold 在既有网格提交后使用自有材质。原绘制程序保留输入、原贴图和按住效果，末端乘 Alpha。各条轨迹沿其既有位置代码，三片材质和引导按可见副本持有，稳定值避免重复写自有材质。Steam 版本、D3D11 和材质合同不符不换画面。资源 SHA256 见索引。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `OwnedHoldOpacity`。自有 Hold 透明度保留 D3D11 和着色器检查。

- `assets/Mods/InFalsusChartExt/ifce-hold-opacity.bundle`，SHA256 `05D6A26CEF5ACC77D2BB31694C13FE6E84E97F06D02ADBD0446164F24D37F869`，0 行。
