# SongTitleFontFallback.cs

> 源码：InFalsusChartExt/Features/Fonts/SongTitleFontFallback.cs
> SHA256：AD41C2C7A75E6EB15E54852B0DB8A9DECE4AD7C8128F5205109115ACAC42E4C3
> 代码行数：238

Steam 1.0.7 的选曲大卡 _OS 及小卡 _tS 在原生布局前，为已发布自制曲解析当前语言的 SongTitle。沿 CustomSong 的整标题覆盖判定，有一个或多个非空白字符在原活动 face 缺失，且 Source Han Sans SC 覆盖全部非空白字符时，仅在当前标题绑定使用自有 OFL 字体。FastText 以该字体整形整标题，已有字符的字形和宽度也可能随之变化。原方法继续发布文本、测量、颜色、裁切和滚动。Finalizer 退役临时卡片字段，原卡在正常重绑时重新给标题写家族。

缓存限 32 个原 face 覆盖和 8 个自有家族，原生 FontEntry 缓存按游戏进程管理。资源为原始 OFL 文件及许可证。原 face 已覆盖整标题或备用字体无法完整覆盖时使用原家族。变体选择和组合簇按字体与原 FastText 的能力处理，准入仅基于 Unicode 标量覆盖。
