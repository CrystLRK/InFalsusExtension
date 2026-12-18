# CommonScreenRenderGraph.cs

> 源码：`InFalsusChartExt/Features/SceneControl/CommonScreenRenderGraph.cs`
> SHA256：`C36CBD957C115C4BE5D7DC8345235B746F5E5B566AB0F8B9BCEC1083A629BAB5`
> 代码行数：491

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `CommonScreenRenderGraph`。公共 SCREEN 的渲染图仍核对图形后端、相机及着色器变体。专属资源另行核对。

## 2026-12-17 Steam 1.5 首轮

新管线移除旧后处理入口。本轮仅在绘制输入处跳过未验证效果并提示，保留谱面事件、时长及音符。空素材列表不能通过文件校验，退出仍清理提示和资源。

## 2026-12-18 天空区底色与 SCREEN

新版使用 UberPostPassData，按当前帧设置 LUT、暗角、颗粒和 Bloom。装箱值独立复用，完整写回未启用项，按相机帧核变体。六级以内金字塔与自有材质按会话释放。 复测 PRISM 四档、倒退、切谱和关闭。
