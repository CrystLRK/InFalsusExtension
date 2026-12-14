# ReplayFrameMetrics.cs

> 源码：InFalsusChartExt/Features/Replay/ReplayFrameMetrics.cs
> SHA256：`71ECB308C1C2D21C5510FE4A341BB47A433288F70CDB47CAF5F39EF5F216103B`
> 代码行数：327

## 2026-12-14 回放末判与分段采样

临时主线程采样。Next 以相邻 Tick 为界，Enter/Close 用本局实例和序号配对，嵌套并集与各段包含耗时分别计算。Commit 更新固定直方图和最慢 16 份样本。ReadNativeGc 以 16 个有效区间读增量，ReadTimings 复用单条缓冲，仅汇总新时间戳的有效值。Print 只在结束调用。验收同谱开关录制、重进、漏后置、关闭采样能力和分配。

## 2026-12-14 回放末判与分段采样

BreakWindow 在跳帧或未闭合时截断 IL2CPP 计数基线。按区间输出 Tick 后到 Late、Late 后到下个 Tick、Present 余项的累计与峰值。余项只分解 Present，不叠加到并集。
