# PluginEnvironment.cs

> 源码：`InFalsusChartExt/Bootstrap/PluginEnvironment.cs`
> SHA256：`BE04BCA07FA84A3974424F06FAE6104519E22D7909B931D51F346BC640F9C1E5`
> 代码行数：129

## 职责与复核范围

为两种加载器提供配置、路径与日志入口。检查启动初始化、路径缺失和重复退出，不让一个加载器的对象跨到另一个。

相关类型包括 PluginLoaderKind, PluginEnvironment。

复核入口包括 Initialize, ResolveGameRelative, NormalizePath, ResolveFallbackGameRoot。
