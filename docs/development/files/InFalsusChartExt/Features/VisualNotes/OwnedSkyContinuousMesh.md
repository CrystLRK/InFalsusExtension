# OwnedSkyContinuousMesh.cs

> 源码：`InFalsusChartExt/Features/VisualNotes/OwnedSkyContinuousMesh.cs`
> SHA256：`C5ACC51C9D55C592357FE2AF6F3136EE0FE9300C94B941F2F5118AB9765F0136`
> 代码行数：168


## 2026-12-02 持续数学与编辑链修订

独立复制SkySafeArea._KZ材质准备/颜色平方插值与_lA._aB四顶点六索引/三UV通道。仅自有GameObject实例使用自有Mesh及已克隆Material；逐段原始u求左右缓动，纵坐标映射有符号W。保留MissingRange、首尾标志、配色/阴影与原形状进度。每个实例随池重绑定路径，销毁释放Mesh不释放调用方Material；纯数学路径按谱代缓存。裁切行变化时重建缓冲，下一步性能自查需消除每行切换分配。测试映射：原生恒速几何/UV参照、跨速四段、净零折返、配色/阴影和池复用；尚未构建或GPU验证。 缓冲已改为固定行容量，已消费区间退化到精确裁切边界，不随每次裁行分配。
