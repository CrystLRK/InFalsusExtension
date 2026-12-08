# PracticeRuntime.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeRuntime.cs`
> SHA256：`2E94D5F46A660A497C6B3AF275DDF4247F82ECA728895302C89AED705E5876FC`
> 代码行数：210

加载器入口在可操作的 SongSelectScene 显示 Practice 按钮，目前只面向已验证的自制谱。点击刷新快照，原选曲身份复核后获取独占栈项和音频所有权。每帧转发独占窗口，焦点丢失和卸载接收独立释放。与回放共用接口仍待主代理统一，现有入口可从 PracticeRuntime 抽离互斥管理。

TryOpenSelectedChart 接收已捕获的选中难度及独立访问工厂。宿主重查选中谱、准备独立曲谱/音频和选曲栈租约，成功后转移给访问实例。同一窗口只容许一个访问。IReplayWatchLauncher.TryStart 可调用该入口，回放端仍负责真实身份/参数来源和 IReplayPlaybackHost 实现。
