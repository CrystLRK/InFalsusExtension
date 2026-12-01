# TrackFadeTargetPolicy.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SceneControl/TrackFadeTargetPolicy.cs`
> SHA256：`8C8D172030096BC9C82A0E06A58F5A3299BD9019F98CF62C5FE2C8D1ACAB200E`
> 代码行数：57

## 现行职责（2026-12-01）

F01：只采集已核实轨道角色，保护键名/按键UI/判定线/音符/特效。

## 入口、数据流、所有权及生命周期

Collect在owner更换时从真实master建立缓存；纯IsTargetPath按角色树核验，天空轨道面单独允许；同时排除FastText/Constrained2D及实际notes子树。没有shader白名单放宽或原材质修改。

## 性能、原生边界与测试映射

T01实际76个资产目标分类、UI/判定线反向边界与owner换代；分层遍历/字符串仅初始化分配。真实Unity组件查询双构建与实机另验。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）
