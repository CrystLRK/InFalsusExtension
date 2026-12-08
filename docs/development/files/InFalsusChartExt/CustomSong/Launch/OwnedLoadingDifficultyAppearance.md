# OwnedLoadingDifficultyAppearance.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/OwnedLoadingDifficultyAppearance.cs`
> SHA256：`3D50EADF7FCAB24A64207A64A9FC84B61B219348665400D727BFEDA44C33EA48`
> 代码行数：116

## 2026-12-08 实机反馈修订

LoadingTransition 在原难度显示准备后读取本档长名和标题颜色，更新本档文本及已确认的 C2D 背板图层。复用已有材质换色及字形检查，退出、失败时恢复仍由此处应用的材质、字体和色值。
