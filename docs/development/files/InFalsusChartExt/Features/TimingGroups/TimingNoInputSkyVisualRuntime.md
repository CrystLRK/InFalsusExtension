# TimingNoInputSkyVisualRuntime.cs

> 源码：`InFalsusChartExt/Features/TimingGroups/TimingNoInputSkyVisualRuntime.cs`
> SHA256：`D422E742A79CBE4B65D079F424CC65756D160CDFCAF4C0D25C7D46AED93E8BD0`
> 代码行数：1032


## 2026-12-02 持续数学与编辑链修订

noinput/noclip Sky仅自有实例迁移至OwnedSkyContinuousMesh，完整配色/首尾/阴影与括号阶段保留。加载时路径按全段W极值建立区间索引，净零/反向可见，不再端点拒绝或改原生mesh；noinput按authored消费和结束，noclip整条保留并按原后方距离窗口退出。旧负长MirrorArea与缓存字段写入及其诊断退役。路径按谱代、mesh按Entry，切谱统一清理；当前仍需生命周期/几何/双构建检查，不宣称实机通过。

## 2026-12-06 自有 SkyArea 尾缘修订

UpdateEntry 仅给独立 BandMesh 传入有符号尾缘资格，ShadowMesh 沿原布局。目标实际负向区间与端点窗口由 OwnedSkyContinuousMesh 检查。同一条已编译的普通负速天空与作者 NOINPUT/NOCLIP 沿各自原裁切、资源、范围和退役条件。BuildRanges 的首尾连接/范围、括号、隐藏和时钟保持。测试映射为 Acid God 原作正反例、两类视觉生命周期、暂停恢复和换代。
