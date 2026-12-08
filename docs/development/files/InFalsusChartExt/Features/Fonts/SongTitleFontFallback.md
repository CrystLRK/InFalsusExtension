# SongTitleFontFallback.cs

> 源码：InFalsusChartExt/Features/Fonts/SongTitleFontFallback.cs
> SHA256：97AC4973F3F2B877B70F584D02DA07C252BCDE7CB429C2BF770092270ED5950F
> 代码行数：255

Steam 1.0.7 的选曲大卡 _OS 及小卡 _tS，在原生卡片计算布局前，为已发布自制曲解析当前 SongTitle，仅当原标题所有非空白 scalar 都无原字形且 OFL 完整覆盖时，临时给卡的标题家族输入提供私有 Source Han Sans SC。原方法继续发布文本、测量、颜色、裁切和滚动。Finalizer 退役临时卡片字段，原卡在正常重绑时重新给标题写家族。缓存限 32 个原 face 覆盖、8 个自有家族，原生 FontEntry 缓存按游戏进程管理。资源为未加工原版 OFL 文件及许可证。原有有效字形的混排、组合字符、字库无覆盖均回原。
