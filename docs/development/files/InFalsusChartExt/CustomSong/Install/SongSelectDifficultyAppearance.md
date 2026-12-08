# SongSelectDifficultyAppearance.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Install/SongSelectDifficultyAppearance.cs`
> SHA256：`DEA76E6379ADCFC883D0613F700788E70F445D01BCF44EE9FC798E42CD32D42D`
> 代码行数：331

## 1.0.0 四槽作者外观和三页显示

选曲刷新从当前发布曲目及实际语言取已解析短名，活动语言变化触发重新绑定，继续用两原 C2D 的 RGB-only 和本地化回退。

## 1.0.0 普通选曲难度外观

现有普通选曲四槽绑定按发布库、实际曲目及原 SideCar 取两份本地化缩写。仅目标实例可用时修改标题 FastText 文本与原单色 C2D RGB，由 C2D 继续合成原本地和父级 Alpha；C2D 禁用颜色或分色时仅消费有效文字。换曲、锁定、换库及退出撤回各自原键和仍由覆盖持有的 RGB。复用原动画、布局与材质。双加载器和实装片段、生命周期测试见外置选曲颜色修订。
