# SkynoteVisualPose.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteVisualPose.cs`
> SHA256：`DE03CFD2AB27F9C016F9999C50976237D53F82CB04ABEB7D9CB17C97F060ADB7`
> 代码行数：75

## 现行职责（2026-12-01）

F04：Skynote自有网格与命中光效共用位置计算。

## 入口、数据流、所有权及生命周期

LocalPosition完整保留原平面/3D高度、组积分与角度偏移；TryWorld从真实Flick backing平面一次缓存尺寸/朝向，通过父级Transform得到实际世界pose和90%可见高度。Reset随光效owner退役。

## 性能、原生边界与测试映射

T05平面/3D/组角度与负速位姿一致、父级旋转非均匀缩放、模板重新加载；不取天空基准或旧池Transform。仅模板变化读4顶点，正常每帧无数组/字符串。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）
