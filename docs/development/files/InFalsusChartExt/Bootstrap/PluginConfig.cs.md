# PluginConfig.cs

> 源码：`InFalsusChartExt/Bootstrap/PluginConfig.cs`
> SHA256：`277EDCA4AEBC8EE9A6F45B668209F21B7BD1D7AE0C200AC55321AB4E884C7D8E`
> 代码行数：226

## 职责与复核范围

为两种加载器提供配置、路径与日志入口。检查启动初始化、路径缺失和重复退出，不让一个加载器的对象跨到另一个。

相关类型包括 PluginConfig, PluginConfigCategory, PluginConfigEntry。

复核入口包括 Category, ReadLegacyValues, Bind, Save, ConvertLegacy。

## 2026-12-18 rc2 独立天空区显示

PluginConfigCategory.Bind增加可选importLegacy，默认沿用旧导入。BepInEx中仅本次括号设置及本地迁移标记不从Melon历史值生成默认值。已有Bep配置由原绑定读取。Melon直接读原分类。只影响启动绑定，验证两边首次、重启及其它键不变。
