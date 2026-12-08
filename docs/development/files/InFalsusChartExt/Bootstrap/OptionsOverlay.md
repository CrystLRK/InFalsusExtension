# OptionsOverlay.cs

> 源码：`InFalsusChartExt/Bootstrap/OptionsOverlay.cs`
> SHA256：`415F83055F4BB78C8AFA9AA4DD43029A8D778E1AE73D1F67607ADC1FAB8CC582`
> 代码行数：235

F8 插件面板和既有双加载器 PluginConfig 适配器。ShowProjectedScore 默认关，切换立即改变自有 HUD 显示偏好，并经已有配置保存接口持久化。无游戏成绩/存档调用；其它选项维持原入口。新配置独立，0.5.0 忽略未知键。测试及回退见 implementation/assist/hud。

F8 在原游玩场景之外提供本地回放面板。SaveLocalReplays 通过双加载器配置保留开启的默认值，注册完整原生录制来源后才显示开关；关闭作废活动录制。列表和导入可独立使用；观看只交接给已绑定的独立宿主。

配置初始化注册独立回放观看入口。F8 本地回放经当前选曲绑定进入私有玩法。

当前相容 Steam 配置注册普通地面来源时，默认开启的自动保存选项进入 F8，设置变更仍沿插件配置层。
