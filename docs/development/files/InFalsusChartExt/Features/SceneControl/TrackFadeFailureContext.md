# TrackFadeFailureContext.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SceneControl/TrackFadeFailureContext.cs`
> SHA256：`4B29D7B9948F035CBDE54ECCEC9AFD573DC89BE1BB35FCED94E51EDA00E0CA12`
> 代码行数：74

## 现行职责（2026-12-01）

F05：既有失败提示的有界英文ASCII上下文，每谱代最多32详情及1汇总。

## 入口、数据流、所有权及生命周期

Report按renderer/material实例去重；Reset只有谱代改变才清计数，同代owner变更更新身份但不重新获得32条预算。仅失败读取完整路径/实际关键词/alpha，不自动采样/写盘。

## 性能、原生边界与测试映射

T02同source/target去重、同代换owner仍总限32、下一代恢复、非ASCII及控制字符转义；正常成功路径无字符串枚举。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责（2026-12-01）

F05：既有轨道失败提示的一次有界必要上下文。

## 入口、数据流、所有权及生命周期

Reset按generation/owner清空；Report按renderer/material实例去重，上限32条与一次汇总；仅失败时获取路径/关键词/alpha，ASCII转义输出。无读回/写盘/自动采样。

## 性能、原生边界与测试映射

T02去重/超限/换代/控制字符及非ASCII转义；未改变准入。正常成功路径无字符串或关键词分配。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）
