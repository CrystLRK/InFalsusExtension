# SongTitleFontFallback.cs

> 源码：InFalsusChartExt/Features/Fonts/SongTitleFontFallback.cs
> SHA256：`C91B70409473528EDC887F89E9640D4ED1662B6F8BAC09DE757FB9C7C95E8AEE`
> 代码行数：425

Steam 1.0.7 的选曲大卡 _OS 及小卡 _tS 在原生布局前，为已发布自制曲解析当前语言的 SongTitle。沿 CustomSong 的整标题覆盖判定，有一个或多个需要字形的字符在原活动 face 缺失，且 Source Han Sans SC 覆盖全部需要字形的字符时，仅在当前标题绑定使用自有 OFL 字体。FastText 以该字体整形整标题，已有字符的字形和宽度也可能随之变化。原方法继续发布文本、测量、颜色、裁切和滚动。Finalizer 退役临时卡片字段，原卡在正常重绑时重新给标题写家族。

缓存限 32 个原 face 覆盖和 8 个自有家族，原生 FontEntry 缓存按游戏进程管理。资源为原始 OFL 文件及许可证。原 face 已覆盖整标题或备用字体无法完整覆盖时使用原家族。空白、控制字符、格式字符及变体选择符不触发缺字回退，它们仍由原 FastText 处理。其余字符按 Unicode 标量覆盖决定准入，组合簇按实际字体整形。

## 2026-12-08 实机反馈修订

复用当前字形覆盖检查和有限的备用字库。补接独立自制谱加载层、游玩信息标题和成绩标题，在原赋字调用期间提供当前曲目、当前字体样式可用的 family，随后归还调用者字段。难度和谱师标签按实际字符串调用同一覆盖检查。

## 4fc930a 实机反馈修订

撤销针对 GameScene 局内 SongInfoContainer._qCA 的值类型 Harmony 接入，改由合法自制载入及重开以实际 SongId 临时提供备用字体。

## 大卡数字与重演补字

重演复用现有字形覆盖与私有字体。在原 Start 前准备两份局部字体引用；早期场景未命中时，按已发布的动态标题或直接字符串核对两节点，然后保留原 TextParameters 重提该字形。
