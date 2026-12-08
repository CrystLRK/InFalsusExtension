# ReplayLibraryOverlay.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayLibraryOverlay.cs`
> SHA256：`61325C70C1FD469F6D486F9A1B64341684D357CD84DD225150A5859694A29737`
> 代码行数：268

由 F8 的插件原面板打开，在游玩场景外提供本地列表、刷新、路径粘贴、导入和错误显示。读取、写入和列表枚举在后台一次一项；Unity GUI、选谱快照和启动交接留在主线程。离开面板或替换宿主时作废待观看请求，异步读出的游标由消费者接管或释放。

独立选择器绑定 IReplayWatchLauncher。TryPrepare 提供冻结玩法参数、版本身份和选中谱的所有权令牌。TryStart 重新确认选择，成功才接管游标并进入隔离播放。宿主缺失时按钮显示暂不可观看。

真实选曲目标可提供值数据检查，在文件工作线程比对宿主支持的相位。文件或能力错误留在列表，成功后在主线程移交已验证游标。
