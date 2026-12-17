# NativeDetourHook.cs

> 源码：`InFalsusChartExt/Core/Native/NativeDetourHook.cs`
> SHA256：`75F91E5FB7604502F2063095F9BF27CA509C45DC31904760FFDDC3AEB3DE6E13`
> 代码行数：85

## 职责与复核范围

描述当前包装类型和原生调用边界。复核成员签名、值类型布局、加载器差异及失配拒绝。仅在对应宿主有效时使用，避免逐帧反射。

相关类型包括 NativeDetourHook。

复核入口包括 Attach, Detach。
