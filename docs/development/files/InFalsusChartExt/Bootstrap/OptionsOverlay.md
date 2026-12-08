# OptionsOverlay.cs

> 源码：`InFalsusChartExt/Bootstrap/OptionsOverlay.cs`
> SHA256：`29BDCAFF623553970498D1A661145A6F5CE45847ED9C2F29F8CB83F7C72073E4`
> 代码行数：220

F8 插件面板和既有双加载器 PluginConfig 适配器。ShowProjectedScore 默认关，切换立即改变自有 HUD 显示偏好，并经已有配置保存接口持久化。无游戏成绩/存档调用；其它选项维持原入口。新配置独立，0.5.0 忽略未知键。测试及回退见 implementation/assist/hud。

F8 在原游玩场景之外提供本地回放面板。自动录制开关将在正式局的输入采集与结束信号接通后显示。列表和导入可独立使用；观看只交接给已绑定的独立宿主。
