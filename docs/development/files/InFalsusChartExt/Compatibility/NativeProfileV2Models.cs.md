# NativeProfileV2Models.cs

> 源码：`InFalsusChartExt/Compatibility/NativeProfileV2Models.cs`
> SHA256：`C3F2234FB823FF2D3377EEE5B54663155029FC0FDC2F51CB38F2578A944D5575`
> 代码行数：356

## 职责与复核范围

描述当前包装类型和原生调用边界。复核成员签名、值类型布局、加载器差异及失配拒绝。仅在对应宿主有效时使用，避免逐帧反射。

相关类型包括 NativePresentationProfile, NativeCapacityScannerProfile, NativePatchTargetProfile, NativeCapabilityParser。

复核入口包括 Int, String, OptionalString, OptionalInt, OptionalLong, TryParseInteger, Parse。
