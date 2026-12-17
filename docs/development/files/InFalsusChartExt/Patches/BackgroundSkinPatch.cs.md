# BackgroundSkinPatch.cs

> 源码：`InFalsusChartExt/Patches/BackgroundSkinPatch.cs`
> SHA256：`EFDBA94D8C108B932888D9DE22DD9A75376F5F4154FFC4F5D8BE2024929482A6`
> 代码行数：22

## 职责与复核范围

按已解析的背景入口把当前材质送到 BackgroundSkin.Apply。核入口缺失与切场恢复。

相关类型包括 BackgroundSkinPatch。

复核入口包括 Prepare, TargetMethod, Postfix。
