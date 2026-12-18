# CommonScreenRenderGraph.cs

> 源码：`InFalsusChartExt/Features/SceneControl/CommonScreenRenderGraph.cs`
> SHA256：`91456D6F7B71BBE6E8AE8802F57AFF4ECC3B523E42FCE68A4BA08EC79C111FA3`
> 代码行数：509

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `CommonScreenRenderGraph`。公共 SCREEN 的渲染图仍核对图形后端、相机及着色器变体。专属资源另行核对。

## 2026-12-17 Steam 1.5 首轮

新管线移除旧后处理入口。本轮仅在绘制输入处跳过未验证效果并提示，保留谱面事件、时长及音符。空素材列表不能通过文件校验，退出仍清理提示和资源。

## 2026-12-18 天空区底色与 SCREEN

新版使用 UberPostPassData，按当前帧设置 LUT、暗角、颗粒和 Bloom。装箱值独立复用，完整写回未启用项，按相机帧核变体。六级以内金字塔与自有材质按会话释放。 复测 PRISM 四档、倒退、切谱和关闭。

## 2026-12-18 Steam 1.5.0b 与 SCREEN 复测

1.5 系在当前相机渲染器的 UberPass 取 0 至 9 号颗粒预设，读取异常只影响颗粒。10 继续用谱面清单。旧游戏仍读原有 PostProcessData。
