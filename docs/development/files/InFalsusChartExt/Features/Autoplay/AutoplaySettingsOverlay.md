# AutoplaySettingsOverlay.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Autoplay/AutoplaySettingsOverlay.cs`
> SHA256：`7264A752211750DC4942AA031513156BC7E7AFD6BDA2453C11444419F56D8FBF`
> 代码行数：589

设置Gameplay页自有Canvas覆盖层：Attach/Sync/Hide绑定实际panel，Ensure创建模式/地面限制/剧情重演按钮，Refresh按语言更新标签，Tick/OnGUI与TryClick用原有输入去重，不修改原设置组件/存档模式。失败日志限次，不让附加UI带偏普通设置。

新增重载/取消按钮和状态区，RefreshReload按完整曲库协调器CanStart/CanCancel更新置灰及原因，实际动作再核权限/来源，不自动触发。仍只在真实Gameplay面板显示，重载中可取消准备；Leaving后不能重复提交。T01/T11/T16验证输入及关闭；普通设置按钮语义保持，Idle无文件I/O，整体UI帧性能待用户验证。完整回退publisher_before及901daede/before。

同一原设置覆盖层的范围行提供 Ground/Sky 两按钮，复用 OnGUI/Tick 点击去重和本地化分支。只有两边自动地面写入均收尾才允许进入 Sky，忙时显示收尾后重试，手动重试成功后变更选择。

## 2026-12-08 实机反馈修订

在现有音符设置画布放置从 F8 迁入的五个控件。地面/天空复用各语言的开关格式和同一禁用样式，阻挡原因独立显示。原自动判定范围逻辑、切换按住行为和游戏设置页生命周期继续沿原路径。

## 背景默认加载与加载难度字色

移除自定义谱面背景开关的控件和点击路径，后续设置行上移。背景贴图重新载入仍是显式操作。
