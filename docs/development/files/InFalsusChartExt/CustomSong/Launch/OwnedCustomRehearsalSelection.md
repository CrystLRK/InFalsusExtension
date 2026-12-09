# OwnedCustomRehearsalSelection.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/OwnedCustomRehearsalSelection.cs`
> SHA256：`C55B08D6368ADCBFCFB5BB2D56B98B0DD8962FD784E7AF9A016631A57EAECB2A`
> 代码行数：64

## 2026-12-08 实机反馈修订

自制谱重演的独立难度阶段。片头缺失或失败时先显示青蓝横幅，随后提示继续使用原选曲难度和开始控件。只持当前场景、曲目、曲库代次，按原选择变化、退出或消费时释放，无官方剧情或卡牌对象。

## 8adddba 实机修订

缺失片头时调用原普通横幅，按原动画完成交回选曲的输入和现有难度/开始控件。曲档、场景、曲库换代和取消撤回原横幅请求，不重复播放片头。
