# SkynotePresentedPose.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynotePresentedPose.cs`
> SHA256：`D912294111C6E5DB22DCDB3DA5B962CE335356F79D85FE33032AC3EE3E4CA9AC`
> 代码行数：47

## 现行职责（2026-12-01 可见姿态锁定与亮度）

仅数值的可见平面及事件姿态；plan由调用方owner envelope管理。

## 入口、数据流、状态与生命周期

IsValid检查几何数值/非零缩放；Bind记录源/原生ID、谱代、Track/parent指针及实例ID、pass和时钟；Matches核当前目标身份。不保存原生记录或池对象。

## 所有权、原生边界与性能

两级root/backing变换保留负缩放/非均匀缩放；只随可见Visual及256事件存在。测试身份变更、池复用、坏值、无跨谱借用。

仅自有Skynote呈现；原判定/计分/音效/皮肤外观与原生正常流程保持。真实Unity/GPU待用户验收。修改前像backups/skynote_pose_brightness_20261201/implementation-before。

## 历史（与现行职责冲突时以现行职责为准）
