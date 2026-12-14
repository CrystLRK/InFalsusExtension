# BuildProfile.cs

> 源码：`InFalsusChartExt/Compatibility/BuildProfile.cs`
> SHA256：`20F60BC768D0373A0D60CED90BAFF45C839B21854E137DA17E24E6F8E7C75B9F`
> 代码行数：367

## 2026-12-14 版本校验

启动时仍按 GameAssembly 和 metadata 两项 SHA256 选择一份配置，原布局和方法校验不变。SupportsFeature 检查当前配置的 verifiedFeatures 位集。未匹配、空表或未声明均关闭。启动日志中的 verifiedFeatures 为声明值，各入口仍独立核对所需能力及资源。
