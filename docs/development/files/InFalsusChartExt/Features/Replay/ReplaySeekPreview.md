# ReplaySeekPreview.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplaySeekPreview.cs`
> SHA256：`C5F9701F0FC5F3061FC548CD70732482CFDA8EC4872506A4F84485D9EA14AE13`
> 代码行数：612



## 2026-12-10 回放定位与 SETCOLOR

从已编译音符和扩展定义构建时间组范围索引，准备独立可见窗，再和旧画面同帧交换。

## 2026-12-12 练习与回放游标、预览表演

验证 Track、当前谱面及编译身份。按选点生成可见窗，并在换场后的练习中复用纯托管全曲数据。

## 2026-12-12 练习预览与继续原局

BuildGeometry 只在原生和 SkyBlock 之间用原生 ID 排重，跳过显式载体。独立列表以 VisualId 保留，复用天空区连接和游玩画面。Prepare 范围内采用选定时间并用 finally 恢复。按组二分查显隐，双缓冲按请求和场景发布。Hide 清待发布帧，换谱释放输出。检查同号不同物件、正反拖动、过尾与影子透明度。
