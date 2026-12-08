# OwnedLoadingDifficultyAppearance.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/OwnedLoadingDifficultyAppearance.cs`
> SHA256：`3B7A4FA1B819B453D16C23393A944FAF73E3A23E54DBFDE849CFF9EC47318509`
> 代码行数：116

## 2026-12-08 实机反馈修订

LoadingTransition 在原难度显示准备后读取本档长名和标题颜色，更新本档文本及已确认的 C2D 背板图层。复用已有材质换色及字形检查，退出、失败时恢复仍由此处应用的材质、字体和色值。

## 4fc930a 实机反馈修订

仅用 _lA 各槽明确供给的 LevelBg、Seperator、Box 与 JacketFrame 素材处理加载难度色。大背景和遮罩交原生路径。
