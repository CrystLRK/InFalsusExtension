# SongTitleFontCoverage.cs

> 源码：InFalsusChartExt/Features/Fonts/SongTitleFontCoverage.cs
> SHA256：`77F1D6D152C8F6E42E7368D2D298A3B95A42E7702C382CBACE0923A3B644128C`
> 代码行数：66

从 Unity Player 自带的 HarfBuzz 获取目标字体的 Unicode 映射。使用只读固定缓冲，按反序释放 HB 临时对象及本次 DLL 引用。只在已发布自制曲的标题绑定发现未缓存字体时读取。无 UI、渲染、协议或共享原生写入。

## 2026-12-17 1.5 包内列表、界面与加载页

整串按实用字面索引检查。缺字才从 font.otf 和已准备的本机字体挑完整字面，核字体表并构造独立 LayerFontAsset。按字面缓存，失败保留原字，退出销毁。旧 FastText 路径保留首字面。
