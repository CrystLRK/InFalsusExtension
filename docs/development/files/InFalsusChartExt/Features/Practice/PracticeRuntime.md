# PracticeRuntime.cs

> 源码：`InFalsusChartExt/Features/Practice/PracticeRuntime.cs`
> SHA256：`39CDC89A7E69D88F48A7840792314C5317F425ABF34B4D1272EC0183B968CC2F`
> 代码行数：176

加载器入口在可操作的 SongSelectScene 显示 Practice 按钮，目前只面向已验证的自制谱。点击刷新快照，原选曲身份复核后获取独占栈项和音频所有权。每帧转发独占窗口，焦点丢失和卸载接收独立释放。与回放共用接口仍待主代理统一，现有入口可从 PracticeRuntime 抽离互斥管理。
