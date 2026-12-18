# PreparedCustomChartState.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/PreparedCustomChartState.cs`
> SHA256：`D2073CF95C09417191BF8E48FFE741C775FB177C535508F2D045E10DF184CE94`
> 代码行数：128

自制谱预编译状态发布时过滤 groupId 非法的目标模式及 HIDEGROUP 组索引，保留其余记录的顺序和当前谱代发布边界。

## 2026-12-18 天空区光纹总开关

安装已编译自制谱状态后，仅有 SkyArea 目标且 glow=0 时预热普通材质。Line 不触发。预热失败保留原渲染，切谱由既有 Reset 清理。

## 2026-12-18 免判组首方括号

构造时可接收 practiceSkyHeads，交给当前 Prepare 返回的私有帧。原完整谱入口默认空，安装失败经 DiscardPrepared 回收。快照及原生 ABI 不变，不增加每帧工作。核对完整谱、重试和裁首。
