# SkyBlockVisualRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SkyArea/SkyBlockVisualRuntime.cs`
> SHA256：`848CDE88CD8AB2693B35B612BCC27E747A82BB6ACCE6EC6AB7535EDE53E70848`
> 代码行数：1453


## 2026-12-02 持续数学与编辑链修订

自有SkyBlock每谱构建ContinuousVisualPath缓存及全段W极值窗口，正常成功消费按authored时间和原判定状态，Miss/Bomb保留规则不变。自有Band/Shadow各自拥有OwnedSkyContinuousMesh，替换旧_KZ调用而不触碰普通原生对象；池重用重新绑定路径，切谱/销毁先释放Mesh。TryGetVisualTiming允许有符号/净零积分，不再回退或交换端点。发光横向范围改用authored形状进度与判定状态，不改判定/计分/记录。测试映射：Echoes四段、折返/停速、成功/未接中/Bomb、首尾相接、hidegroup和暂停/回拖/重试；当前接线待专项/双构建。

## 2026-12-06 自有普通 SkyBlock 尾缘修订

UpdateEntry/UpdateOwnedMesh 仅给 SkyBlockMode.Normal 的 BandMesh 传入有符号末端资格。BombArea 与 ShadowMesh 沿原路径。正常成功消费、未接中保留整条、IsFirst/IsLast 和 GetRenderRange 均作为原输入传给自己的网格。测试映射为普通块真接缝、非目标负对照、切谱前释放材质和路径。

组角度只进入自有带/地影的几何提交。现有头根和每个作者采样深度沿同一轨道飞行轴，带本体用完整轴，地影使用它在原地平面的投影，方括号沿已移位的原本体头根。保持既有分组、合并、裁切、过线、UV、signed mode 及判定；所附 Mesh 仍属原实例。无角度时沿原根与顶点赋值。仅带角度实例在原几何更新上多算轴/法线及逐截面平移，未新增 Mesh 或材质；实机帧耗与像素待验。
