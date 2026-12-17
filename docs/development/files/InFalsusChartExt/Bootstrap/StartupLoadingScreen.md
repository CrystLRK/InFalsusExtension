# StartupLoadingScreen.cs

> 源码：`InFalsusChartExt/Bootstrap/StartupLoadingScreen.cs`
> SHA256：`F38D2DD6ABB7B2EE50D64EBAD5A0B95E115094BF5FC53622E3F0F08B502C3FA6`
> 代码行数：494

## 2026-12-13 静态立绘导出与替换

Begin 启动配置迁移，曲库和曲绘异步更新 _status。Tick 按场景与就绪条件管理原启动生命周期及 60 秒保护。ShowPortraitProgress 仅在 Hub 请求时复用 EnsureCanvas、标题、状态行和提示，DisplayStatus 优先显示英文导出或基准核对进度，不改迁移状态。原启动页已隐藏时可以短暂复用并由 EndPortraitProgress 销毁，不重开原启动流程。OnGUI 共享状态选择。Canvas 创建失败取消立绘任务。测试覆盖原页仍在、已收起、迁移失败、启动超时、单图补回和退场释放。

## 2026-12-13 启动立绘、时间组和连续渲染

启动等待导出批次完成，60 秒和画布故障取消，不重复打开。

## 2026-12-14 字形及录制诊断

启动退路的三个私有样式复用相同 Unity 字体。验证启动提示，保持全局皮肤和图层。

## 2026-12-17 Steam 1.5 首轮

启动页观察 StartUpSceneV2 活动状态，仍按原有加载完成、最短显示时间及退出路径收束。
