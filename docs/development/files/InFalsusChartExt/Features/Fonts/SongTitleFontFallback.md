# SongTitleFontFallback.cs

> 源码：InFalsusChartExt/Features/Fonts/SongTitleFontFallback.cs
> SHA256：CC9AC7BEDF1F2BFC05647DF3405BFDC4FECD698A8A8CD9115864DA0F0B9BF9365
> 代码行数：259

Steam 1.0.7 的选曲大卡 _OS 及小卡 _tS 在原生布局前，为已发布自制曲解析当前语言的 SongTitle。沿 CustomSong 的整标题覆盖判定，有一个或多个需要字形的字符在原活动 face 缺失，且 Source Han Sans SC 覆盖全部需要字形的字符时，仅在当前标题绑定使用自有 OFL 字体。FastText 以该字体整形整标题，已有字符的字形和宽度也可能随之变化。原方法继续发布文本、测量、颜色、裁切和滚动。Finalizer 退役临时卡片字段，原卡在正常重绑时重新给标题写家族。

缓存限 32 个原 face 覆盖和 8 个自有家族，原生 FontEntry 缓存按游戏进程管理。资源为原始 OFL 文件及许可证。原 face 已覆盖整标题或备用字体无法完整覆盖时使用原家族。空白、控制字符、格式字符及变体选择符不触发缺字回退，它们仍由原 FastText 处理。其余字符按 Unicode 标量覆盖决定准入，组合簇按实际字体整形。
