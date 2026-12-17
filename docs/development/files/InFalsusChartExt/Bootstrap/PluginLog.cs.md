# PluginLog.cs

> 源码：`InFalsusChartExt/Bootstrap/PluginLog.cs`
> SHA256：`9EB0A819D3DBDD6894AA001F9C9A28A764900FD436D4F9D5982DA994F82625E6`
> 代码行数：93

## 职责与复核范围

为两种加载器提供配置、路径与日志入口。检查启动初始化、路径缺失和重复退出，不让一个加载器的对象跨到另一个。

相关类型包括 PluginLog。

复核入口包括 Msg, Warning, Error, ToAscii。
