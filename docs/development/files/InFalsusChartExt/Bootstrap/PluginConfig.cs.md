# PluginConfig.cs

> 源码：`InFalsusChartExt/Bootstrap/PluginConfig.cs`
> SHA256：`07A32967808FA1448290673E170BEAD135CE050B7C1E20682361B7366433BF99`
> 代码行数：224

## 职责与复核范围

为两种加载器提供配置、路径与日志入口。检查启动初始化、路径缺失和重复退出，不让一个加载器的对象跨到另一个。

相关类型包括 PluginConfig, PluginConfigCategory, PluginConfigEntry。

复核入口包括 Category, ReadLegacyValues, Bind, Save, ConvertLegacy。
