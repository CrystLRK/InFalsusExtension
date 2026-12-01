# SkynoteVisualPose.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteVisualPose.cs`
> SHA256：`8D1D8D8DB591B92A63C60A18F0E89843DD073D162BDBFA1DE4FF65DABDE97F4A`
> 代码行数：105

## 现行职责（2026-12-01 竖直判定截面与四倍柔光）

新增TryAtJudgment，使用谱面中心/平面或3D作者高度/固定RestPosition.z形成竖直判定截面，不读可见快照、lead、W积分或组角度位移。复用现有模板朝向/尺寸和父级合同；LocalPosition、TryWorld和旧TryAtHit的音符飞行语义保持。方法仅成功反馈调用，模板变化时才读取原有四顶点，无新增逐帧集合。

## 原生边界、所有权与验证

仅自有Skynote反馈，无新原生字段/全局Hook；原判定/计分/音效/飞行和普通Flick保持。测试为本轮实际源码判定截面/早晚/组角度/复用/暂停/全121帧几何/暖态分配夹具，Unity/GPU仍需实机。修改前像backups/skynote_judgment_plane_20261201/implementation-before；具体定稿和中文流程在工作区internal-docs。

## 历史（冲突以现行职责为准）

## 现行职责（2026-12-01 可见姿态锁定与亮度）

保留既有LocalPosition/TryWorld合同，新增模板局部平面与命中时刻缺省姿态。

## 入口、数据流、状态与生命周期

TryTemplate只缓存真实四顶点高度/两级旋转缩放/层与队列；TryAtHit把帧副本NowMs固定为hitMs，仅在无可见快照登记分支算一次局部中心，不参与消费时钟追算。Reset随owner退役。

## 所有权、原生边界与性能

模板变化才读顶点；无新增原生Hook/字段偏移，既有组积分/角度/高度不变。测试命中与消费时钟隔离、反向/零速/角度、模板失效。

仅自有Skynote呈现；原判定/计分/音效/皮肤外观与原生正常流程保持。真实Unity/GPU待用户验收。修改前像backups/skynote_pose_brightness_20261201/implementation-before。

## 历史（与现行职责冲突时以现行职责为准）

## 现行职责（2026-12-01）

F04：Skynote自有网格与命中光效共用位置计算。

## 入口、数据流、所有权及生命周期

LocalPosition完整保留原平面/3D高度、组积分与角度偏移；TryWorld从真实Flick backing平面一次缓存尺寸/朝向，通过父级Transform得到实际世界pose和90%可见高度。Reset随光效owner退役。

## 性能、原生边界与测试映射

T05平面/3D/组角度与负速位姿一致、父级旋转非均匀缩放、模板重新加载；不取天空基准或旧池Transform。仅模板变化读4顶点，正常每帧无数组/字符串。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）
