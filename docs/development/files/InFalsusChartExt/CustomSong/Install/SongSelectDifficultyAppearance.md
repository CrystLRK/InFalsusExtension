# SongSelectDifficultyAppearance.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Install/SongSelectDifficultyAppearance.cs`
> SHA256：`D6C913BCB6592C0376EC18502953F97D63BC0E97A05F9499B5BACF98615D1BB9`
> 代码行数：346

## 1.0.0 四槽作者外观和三页显示

选曲刷新从当前发布曲目及实际语言取已解析短名，活动语言变化触发重新绑定，继续用两原 C2D 的 RGB-only 和本地化回退。

## 1.0.0 普通选曲难度外观

现有普通选曲四槽绑定按发布库、实际曲目及原 SideCar 取两份本地化缩写。仅目标实例可用时修改标题 FastText 文本与原单色 C2D RGB，由 C2D 继续合成原本地和父级 Alpha；C2D 禁用颜色或分色时仅消费有效文字。换曲、锁定、换库及退出撤回各自原键和仍由覆盖持有的 RGB。复用原动画、布局与材质。双加载器和实装片段、生命周期测试见外置选曲颜色修订。

## 1.0.0 已打开页面的难度名称语言刷新

现有 _MN 成功回调仍建立真实选曲、发布库和语言绑定。自制曲主线程 Tick 读到活动语言改变后，仅在绑定仍属于已发布库时将观察到的语言送给同一刷新入口，沿原 _sr 曲目门禁恢复并重绑四槽两个状态。原 C2D RGB-only 通道及键回退规则继续由同一绑定负责。统一验收包含普通与选中状态、切语言后切回及换曲。
