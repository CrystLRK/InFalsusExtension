# TimingNoInputSkyVisualRuntime.cs

> 源码：`InFalsusChartExt/Features/TimingGroups/TimingNoInputSkyVisualRuntime.cs`
> SHA256：`3A373EF4B272BEDC332D129AD116A68C14D7463191AD874DA0E95FD92C1273EB`
> 代码行数：1032


## 2026-12-02 持续数学与编辑链修订

noinput/noclip Sky仅自有实例迁移至OwnedSkyContinuousMesh，完整配色/首尾/阴影与括号阶段保留。加载时路径按全段W极值建立区间索引，净零/反向可见，不再端点拒绝或改原生mesh；noinput按authored消费和结束，noclip整条保留并按原后方距离窗口退出。旧负长MirrorArea与缓存字段写入及其诊断退役。路径按谱代、mesh按Entry，切谱统一清理；当前仍需生命周期/几何/双构建检查，不宣称实机通过。
