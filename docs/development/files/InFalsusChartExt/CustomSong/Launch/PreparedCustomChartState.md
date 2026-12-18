# PreparedCustomChartState.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/PreparedCustomChartState.cs`
> SHA256：`364071D1534B56C640CEFAAAF736A95A80E6DFB91C12D8A241F503ACD4DA4FE4`
> 代码行数：126

自制谱预编译状态发布时过滤 groupId 非法的目标模式及 HIDEGROUP 组索引，保留其余记录的顺序和当前谱代发布边界。

## 2026-12-18 天空区光纹总开关

安装已编译自制谱状态后，仅有 SkyArea 目标且 glow=0 时预热普通材质。Line 不触发。预热失败保留原渲染，切谱由既有 Reset 清理。
