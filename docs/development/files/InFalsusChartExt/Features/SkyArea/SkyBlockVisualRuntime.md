# SkyBlockVisualRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SkyArea/SkyBlockVisualRuntime.cs`
> SHA256：`650EEBD1D7AE46DA0AE2EB66266D54FE550649361A559E7A2475A6CA85AA7A89`
> 代码行数：1507


## 2026-12-02 持续数学与编辑链修订

自有SkyBlock每谱构建ContinuousVisualPath缓存及全段W极值窗口，正常成功消费按authored时间和原判定状态，Miss/Bomb保留规则不变。自有Band/Shadow各自拥有OwnedSkyContinuousMesh，替换旧_KZ调用而不触碰普通原生对象；池重用重新绑定路径，切谱/销毁先释放Mesh。TryGetVisualTiming允许有符号/净零积分，不再回退或交换端点。发光横向范围改用authored形状进度与判定状态，不改判定/计分/记录。测试映射：Echoes四段、折返/停速、成功/未接中/Bomb、首尾相接、hidegroup和暂停/回拖/重试；当前接线待专项/双构建。

## 2026-12-06 自有普通 SkyBlock 尾缘修订

UpdateEntry/UpdateOwnedMesh 仅给 SkyBlockMode.Normal 的 BandMesh 传入有符号末端资格。BombArea 与 ShadowMesh 沿原路径。正常成功消费、未接中保留整条、IsFirst/IsLast 和 GetRenderRange 均作为原输入传给自己的网格。测试映射为普通块真接缝、非目标负对照、切谱前释放材质和路径。

组角度只进入自有带/地影的几何提交。现有头根和每个作者采样深度沿同一轨道飞行轴，带本体用完整轴，地影使用它在原地平面的投影，方括号沿已移位的原本体头根。保持既有分组、合并、裁切、过线、UV、signed mode 及判定；所附 Mesh 仍属原实例。无角度时沿原根与顶点赋值。仅带角度实例在原几何更新上多算轴/法线及逐截面平移，未新增 Mesh 或材质；实机帧耗与像素待验。
## 2026-12-08 非主组普通非尾段完全透明

`AcquireEntry` 按普通 `VisualMembers` 和显式非主组 Alpha 目标租用独立带根 Entry，原 `notesContainer` 下的单位变换承载本体、地影和现有条件创建的左右括号。`UpdateEntry` 在原位姿、色彩和可见括号更新之后按作者时钟取因子。因子恰为零时一次停交整个自有根，包括颜色和独占深度，正值恢复原画。失去几何时只允许拒绝零值输出，重新呈现须等同 Entry 更新。池退场关闭自有根，切谱在既有释放中同时清空有根与普通池。根创建失败清理并沿原自绘创建。

新路径复用已有计分、判定、轨道变换和 SETCOLOR 输入，自己只拥有该 Entry 的呈现根和开关。分数 Alpha 仍待现有透明绘制的同次实际 RGB 附件与完整层发布入口。后续验收映射为 255、0、255，停留零值时过线判定、不出现括号与首次出现两种时段，以及并行分支、暂停和重进。
