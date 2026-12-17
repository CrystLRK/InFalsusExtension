# PngImage.cs

> 源码：`InFalsusChartExt/CustomSong/Assets/PngImage.cs`
> SHA256：`31F51E5AFBA4A1EBD6936B9730EE9C5833F6B30AFA45DC020CC924D21033222C`
> 代码行数：363

## 职责与复核范围

图片或演出资源处理。核缺资源、原图尺寸和演出结束时的归还，渲染仅用匹配当前管线的资源。旧目录表不授权新管线。

相关类型包括 DecodedImage, PngImage。

复核入口包括 Decode, CreateTexture, FlipVertically, Paeth, ReadBigEndianInt32。
