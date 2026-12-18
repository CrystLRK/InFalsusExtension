# LayerLoadingView.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/LayerLoadingView.cs`
> SHA256：`BC378D4E093EF8A0D1A19332D7E8BDD0C158DE4157970F4FB36C750C9F33DCBB`
> 代码行数：290

## 2026-12-17 1.5 包内列表、界面与加载页

1.5 在普通加载赋值入口接一次，遭遇复用。核当前歌曲和真实档，复制画师容器同高对称放谱师。特殊等级与难度颜色只用于自制目标。区分初始空闲与退场，取消、复用和销毁仅还原本次发布值。

## 2026-12-17 1.5 进谱闪退修复

1.5 自有赋值返回后 Begin/Bind，按实例、歌曲 ID、原名、难度和自制 Chart 引用核对。Tick 在进入 1 或首次见 2 时验证已装箱载荷，原生旁路仅官谱基线。空闲不读载荷。Finish 接受请求 ID 或发起对象，完成后等退场，取消立即归还。Release/Clear 恢复仍属本次的值并销毁克隆，异常限报。覆盖未入场空闲、60 秒超时、迟到、复用、错档和官谱切换。

## 2026-12-18 MelonLoader 0.7.4.2708 和 1.5.0b

Melon LayerCanvas 绑定 Il2Cppifapp.Game.Data, Il2Cppifapp.Game.Scenes, Il2CppLowiro.LayerCanvas, Il2CppStr, Layer，保持原先业务路径及旧版类型。 只在构建时或启动时选取对应模板和绑定。对象仍由原有场景或会话管理，无额外帧循环。核对旧模板、Melon 666 项、BepInEx 模板及对应入口的实机表现。
