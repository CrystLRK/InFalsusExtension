# AutoplayInputTickPatch.cs

> 源码：`InFalsusChartExt/Patches/AutoplayInputTickPatch.cs`
> SHA256：`81AD177A876DAB98A9A11CCF93EC4C9BC7C173A2CED84D0DA8528EFFE00117B8`
> 代码行数：44

## 职责与复核范围

在音符时序更新后提交模拟输入。核关闭、普通自动和 ENGINE，未启用时保留原输入。

相关类型包括 AutoplayInputTickPatch。

复核入口包括 Prepare, TargetMethod, Postfix。
