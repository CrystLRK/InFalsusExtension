# LayerFontFallback.cs

> 源码：`InFalsusChartExt/Features/Fonts/LayerFontFallback.cs`
> SHA256：`311EDC429D1DF8ACE70789E12F35970A94EAEE4B0F808DCB68B17785241A04DC`
> 代码行数：127

## 2026-12-17 1.5 包内列表、界面与加载页

整串按实用字面索引检查。缺字才从 font.otf 和已准备的本机字体挑完整字面，核字体表并构造独立 LayerFontAsset。按字面缓存，失败保留原字，退出销毁。旧 FastText 路径保留首字面。
