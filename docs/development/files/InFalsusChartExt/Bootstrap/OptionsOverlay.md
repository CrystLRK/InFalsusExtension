# OptionsOverlay.cs

> 源码：`InFalsusChartExt/Bootstrap/OptionsOverlay.cs`
> SHA256：`93370795CB88500C663ED103FB192F82EA14BD37A8E678A9A0DA954C5FEEE1BC`
> 代码行数：206

F8 插件面板和既有双加载器 PluginConfig 适配器。ShowProjectedScore 默认关，切换立即改变自有 HUD 显示偏好，并经已有配置保存接口持久化。无游戏成绩/存档调用；其它选项维持原入口。新配置独立，0.5.0 忽略未知键。测试及回退见 implementation/assist/hud。
