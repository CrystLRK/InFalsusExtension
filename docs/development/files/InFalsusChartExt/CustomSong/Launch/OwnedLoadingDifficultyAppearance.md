# OwnedLoadingDifficultyAppearance.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/OwnedLoadingDifficultyAppearance.cs`
> SHA256：`F4704366B511D4A1F19D5618B34746C5CB8C665F29F3DF064B76D1417662125A`
> 代码行数：130

## 当前难度主题色

仅在已确认的自制谱启动请求于 _GA/_hA 后读取真实谱档。根据原 _lA 同档素材绑定 Bg、Screen、LevelBg、Seperator、Box、JacketBg、JacketFrame、BackgroundLines，并用 C2D 颜色更新独立 BackgroundGlow。原素材名、透明度、图案层级和非主题区域继续沿原版。长名用原 FastText 值参数更新，保留原文字颜色；完成、失败和换绑归还字体、文本和视觉资源。

其余段落为历史记录。

## 2026-12-08 实机反馈修订

LoadingTransition 在原难度显示准备后读取本档长名和标题颜色，更新本档文本及已确认的 C2D 背板图层。复用已有材质换色及字形检查，退出、失败时恢复仍由此处应用的材质、字体和色值。

## 4fc930a 实机反馈修订

仅用 _lA 各槽明确供给的 LevelBg、Seperator、Box 与 JacketFrame 素材处理加载难度色。大背景和遮罩交原生路径。

## c886927 实机修订

原 _lA 的 DifficultyValue 与 DifficultyValueShadow 是独立节点；在真实谱档上只给第二层阴影写主题 RGB，清理随加载请求，原字形前景和等级文字继续使用原色。
