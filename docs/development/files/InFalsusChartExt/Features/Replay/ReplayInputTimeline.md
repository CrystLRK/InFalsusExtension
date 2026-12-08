# ReplayInputTimeline.cs

> 源码：`InFalsusChartExt/Features/Replay/ReplayInputTimeline.cs`
> SHA256：`CA9D5598CD5555885247BA73EE67382CA50DAE58F4919E908E449C8D84A3D3C7`
> 代码行数：110

## 职责与入口

独立内存轨迹保留已经消费的输入样本、谱时和入口阶段，数组索引即实际消费顺序。开始新时间片段写明确边界，不按帧去重、不按谱刻重排，也不解释调用方的 POD 输入载荷。调用方须值化载荷，排除裸地址和原生句柄。该类型不定盘上 schema、输入 ABI 或播放调度；通用载荷只服务已掌握原生成员的后续适配，夹具使用整数。

`Recorder.TryRecord/TryBeginSegment` 只能按一个独立局次的消费顺序调用。`TryComplete` 由局所有者在正常完成后调用，一次性输出只读快照。`Abort`、非法阶段/非有限时间或超限使整个记录作废，避免发布截断轨迹。无读写文件、原生输入、结果或成绩接口。

## 生命周期、性能与验证

每局调用方独立持有单线程 Recorder 并提供上限；大小受上限约束，几何增长不会越界；同帧/密集事件追加均摊 O(1)，完成时一次 O(n) 拷贝，作废释放引用。公开读取为只读 Span。关联测试及查证在 extension_100_assessment_20261207/implementation/assist，回退 677907a。

文件读取完成整个边界、尾签和阶段校验后，通过 FromValidatedEntries 移交其私有数组；原录制时序和所有权保持。

增加 GroundContact、GroundEvaluation 两类地面录制相位，原相位数字保持。这两类相位仍按实际进入判定调用的次序记录。
