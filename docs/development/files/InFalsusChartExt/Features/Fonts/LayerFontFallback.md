# LayerFontFallback.cs

> 源码：`InFalsusChartExt/Features/Fonts/LayerFontFallback.cs`
> SHA256：`24E37AF750589164E0844864764825DCA3CA73A623C7BDE0D409A2887EAD08D8`
> 代码行数：131

## 2026-12-17 1.5 包内列表、界面与加载页

整串按实用字面索引检查。缺字才从 font.otf 和已准备的本机字体挑完整字面，核字体表并构造独立 LayerFontAsset。按字面缓存，失败保留原字，退出销毁。旧 FastText 路径保留首字面。

## 2026-12-18 MelonLoader 0.7.4.2708 和 1.5.0b

Melon LayerCanvas 绑定 Il2CppLowiro.LayerCanvas，保持原先业务路径及旧版类型。 只在构建时或启动时选取对应模板和绑定。对象仍由原有场景或会话管理，无额外帧循环。核对旧模板、Melon 666 项、BepInEx 模板及对应入口的实机表现。
