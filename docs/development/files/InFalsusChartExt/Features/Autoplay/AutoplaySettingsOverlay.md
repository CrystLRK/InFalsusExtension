# AutoplaySettingsOverlay.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Autoplay/AutoplaySettingsOverlay.cs`
> SHA256：`36E13B20E75FF10114B8D5B70E54E94374DCB561C8E8D0D284BBCB225784CF2A`
> 代码行数：542

设置Gameplay页自有Canvas覆盖层：Attach/Sync/Hide绑定实际panel，Ensure创建模式/地面限制/剧情重演按钮，Refresh按语言更新标签，Tick/OnGUI与TryClick用原有输入去重，不修改原设置组件/存档模式。失败日志限次，不让附加UI带偏普通设置。

新增重载/取消按钮和状态区，RefreshReload按完整曲库协调器CanStart/CanCancel更新置灰及原因，实际动作再核权限/来源，不自动触发。仍只在真实Gameplay面板显示，重载中可取消准备；Leaving后不能重复提交。T01/T11/T16验证输入及关闭；普通设置按钮语义保持，Idle无文件I/O，整体UI帧性能待用户验证。完整回退publisher_before及901daede/before。

同一原设置覆盖层的范围行提供 Ground/Sky 两按钮，复用 OnGUI/Tick 点击去重和本地化分支。只有两边自动地面写入均收尾才允许进入 Sky，忙时显示收尾后重试，手动重试成功后变更选择。
