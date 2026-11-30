# TimingGroupRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/TimingGroups/TimingGroupRuntime.cs`
> SHA256：`86B7A6BDB091A19378A7D80B23320B691881738F39BF9622AE66B8D3AD20E3DD`
> 代码行数：1668

## 现行职责

组速度视觉投影、临时warp事务、当前积分坐标准入。

## 入口、数据流、状态与生命周期

SpeedCurve.Build/Evaluate/MultiplierAt与Inverse/TryInverseNear/CrossesBackAfter/负速区间查询负责现有分段速度积分；EnsureCurves按谱代/事件数构建global、group及BPM阶梯，GroupBpmAt仅供密度。上述算法本轮未改。

ApplyWarp保持GroupRecordDensityRuntime.Apply调用时机；解析当前compiled与合法_IA Memory，核slot owner/compile世代/ID后计算原有投影。原_IA秒须经IsCompiledWindValid与WGlobal(authored ms)一致，不能比较raw时间差；允许1ms或期望积分1ppm的float累计误差，NaN/Infinity/不符积分拒绝。

ApplyVisualFields只在已核owned session写临时start/end/RuntimeLead；Restore按owner、谱代、note ID、仍持有的写值恢复，AcquireSession/ClearSessions复用session。BeginCompile/ResetForChartSwitch先恢复后清缓存；保留暂停时钟和逆函数失败路径。

TryResolveWarpTable核非空、非负index/length与实际数组capacity，使用64位边界计算。TryGetCompiledVisualTimes全局Sky回退同样按WGlobal核积分，允许合法零和反序端点；EnsureCompiledVisualTable缓存绑定compiled owner与compile世代，ResetVisualTableCache清身份。CurrentMs/IsPauseLayerActive/ShouldHoldVisualClock/IsResumeTransition保持原暂停行为；VisualTimeMs、TryGetNativeVisualTiming、GlobalTimeFor、HasNegativeSegment、HasSpeedChange等消费者入口保持。

## 原生与隔离边界

所有写入仍是已有自有分组视觉事务；_IA MemoryObject96/index104/length108、stride16、array header32/length24、note start24/end28/RuntimeLead80，来自当前已核profile。组0/普通原生逻辑不全局替换；不改原生积分/计分/BPM/谱事件。Sessions保存原值与写值/owner/compile/ID，短生命周期回写；GroupCurves与事件快照在谱代重建。

## 性能与验证映射

完整生产源码35检查：大积分、零/负速、临时写入完整还原、错owner/代次/ID/坏slice、不符积分/NaN/Infinity、全局回退/owner缓存失效、真实cataclysm58条事件。无逐帧新全谱扫描；每目标多两次分段曲线O(log N)核对，测试包括零速不可逆时保留原跳过，不宣称能产生不存在的逆解。原生Memory/Unity场景模拟；硬件帧耗待实机。

本轮仅开发候选，尚未Git或部署；前像backups/skynote_record_center_warp_20261130。

## 历史说明（与上述冲突时以上述为准）

## 2026-11-30 当前记录池、完整中心与积分空间修订

现行合同：ApplyWarp先核slot的compiled owner/compile世代/note ID，_IA秒与WGlobal(authored ms)在积分空间核对。IsCompiledWindValid拒绝非有限与不符积分，仅容忍1ms或期望积分1ppm浮点误差，不扩大raw差阈值。全局Sky回退读取同步使用此合同，允许合法零积分和负速端点反序；缓存按owner/compile世代复用。保留原曲线/inverse/暂写与条件恢复，原版判定与积分器不改。每slot增加两次曲线查询，不新增逐帧扫描或分配；职责与原生字段见当前源码，后续专项将补完整方法与测试映射。

## 2026-11-30 当前记录池、完整中心与积分空间修订

自查补齐TryResolveWarpTable的实际数组容量验证：非空/非负之后还须index+length（64位计算）不超数组length，拒绝坏Memory切片；不能仅检查id<声明length。与定稿合法切片门禁一致，未扩大原生修改。
