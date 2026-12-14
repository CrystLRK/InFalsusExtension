# SongTitleFontFallback.cs

> 源码：InFalsusChartExt/Features/Fonts/SongTitleFontFallback.cs
> SHA256：`291213F705D3DCB8A73348A70374641021364B1E1C9EC2647F65D87BAC5E3E08`
> 代码行数：862

Steam 1.0.7 的选曲大卡 _OS 及小卡 _tS 在原生布局前，为已发布自制曲解析当前语言的 SongTitle。沿 CustomSong 的整标题覆盖判定，有一个或多个需要字形的字符在原活动 face 缺失，且外置字库覆盖全部需要字形的字符时，仅在当前标题绑定使用外置备用字体。FastText 以该字体整形整标题，已有字符的字形和宽度也可能随之变化。原方法继续发布文本、测量、颜色、裁切和滚动。Finalizer 退役临时卡片字段，原卡在正常重绑时重新给标题写家族。

缓存限 32 个原 face 覆盖和 8 个自有家族，原生 FontEntry 缓存按游戏进程管理。默认资源为原始 OFL 文件及许可证。原 face 已覆盖整标题或备用字体无法完整覆盖时使用原家族。空白、控制字符、格式字符及变体选择符不触发缺字回退，它们仍由原 FastText 处理。其余字符按 Unicode 标量覆盖决定准入，组合簇按实际字体整形。

## 2026-12-08 实机反馈修订

复用当前字形覆盖检查和有限的备用字库。补接独立自制谱加载层、游玩信息标题和成绩标题，在原赋字调用期间提供当前曲目、当前字体样式可用的 family，随后归还调用者字段。难度和谱师标签按实际字符串调用同一覆盖检查。

## 4fc930a 实机反馈修订

撤销针对 GameScene 局内 SongInfoContainer._qCA 的值类型 Harmony 接入，改由合法自制载入及重开以实际 SongId 临时提供备用字体。

## 大卡数字与重演补字

重演复用现有字形覆盖与私有字体。在原 Start 前准备两份局部字体引用；早期场景未命中时，按已发布的动态标题或直接字符串核对两节点，然后保留原 TextParameters 重提该字形。

## 2026-12-12 自制谱角标缺字

SelectForLevel 按指定来源和角标样式复用原有覆盖检查。来源缺字且外置字库覆盖整段时使用私有字体族，其他情况保留来源字体，不修改共享字体。曲名和重演入口保持原有行为。

## 2026-12-13 普通 Auto 中线与外置字库

两个加载器均从 PluginEnvironment.SharedDataDirectory 下的 resources/fonts/font.otf 取得外置备用字体。SelectFamily 先查当前语言与样式的原字体覆盖，只有缺字才调用 ReadFallback。ReadFontFile 先检查独立 OpenType 文件头、表界限及校验和，再由 SongTitleFontCoverage.Read 经原 HarfBuzz 读取覆盖范围。允许用户更换合规单字体文件。只在备用字体覆盖所需整串时选用私有家族。首次尝试每进程一次，失败保留原字体，记录一次警告，重启可重试。只在首次缺字时读盘和校验。缓存数量与临时绑定释放路径不变。测试包含缺失、截断、损坏、替换、整串覆盖、选曲重绑与重演恢复。

## 2026-12-13 自制曲曲师补字

选曲页 LargeSongCard._OS 与 SmallSongCard._tS，以及曲包 PackSongCardMember._ef 按已发布自制曲的 SongArtist 动态文字绑定，逐节点取实际样式及即将写入的语言。与曲名独立计算完整字形覆盖，沿用外置资源。原版卡片继续设置文本、显隐、位置与裁剪。ArtistBinding 以节点指针、实例 ID 和实际家族记录归属，切回官谱、空值、原字体可显示或备用覆盖失败时只归还自己仍持有的家族。上限 1024，保留已加载场景，退出清除。验证大小卡片、曲包、同节点重绑、曲名与曲师互不牵连、角标借用及字体缺失。

## 2026-12-14 曲师全场景及同向多 Flick

自制曲的 SongArtist 单独按 SongId 解析。BindArtists 对加载层 artist、异象 artistText 的 Constrained2D 和 HUD songArtist、结算 textMapping.Artist 的 FastText 各节点选用整串回退。异象已发布入口及曲包后置核对当前文本再原样重排。复用原有场景入口，歌名未缺字也执行。加载层退出由 TickLoadingArtist 归还原字体，其余沿用实例身份、重绑与场景清理，原字体、外置字形不足或失败均不改共享资源。测试涵盖单曲双副本、无缺字、已发布、异象、加载取消、重用与替换字库。

## 2026-12-14 字形及录制诊断

本节更新旧缓存约定。完整原字优先，其次有效 font.otf，再查预读的三种本机单字体。每个来源限八个样式组合，不按文字无限缓存。测试原字体、缺文件、全串覆盖、符号与缓存满回退。

加载页按请求、曲库代次、层实例、曲目和难度区分进场前空闲与退出。第一次非零核实已发布文本，曲绘等谱面设计克隆完成后再补。测试等待多帧、异常、重进和重演。

曲包大卡、小卡及选择按钮仅对已安装自制包和实际动态文字回退。逐曲卡复用已有 _pc/_ef 清理与发布点，曲名、曲师分开。检查空包、官包、固定文案、回收卡片。

自查补充初始化异常隔离，复用文本不匹配时仅撤销自己的字库，避免残留。

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `SongTitleFontFallback`。仍要求 CustomSong，字形和字体恢复规则不变。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0073`, `IfceLookup0121`, `IfceLookup0122`, `IfceLookup0123`, `IfceLookup0124`, `IfceRef0012`, `IfceRef0013`, `IfceRef0041`, `IfceRef0048`, `IfceRef0070`, `IfceRef0071`, `IfceRef0072`, `IfceRef0088`, `IfceRef0127`, `IfceRef0259`, `IfceRef0260`, `IfceRef0261`, `IfceRef0262`, `IfceRef0263`, `IfceRef0264`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
