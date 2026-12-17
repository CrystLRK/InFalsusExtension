# CommonScreenRenderGraph.cs

> 源码：`InFalsusChartExt/Features/SceneControl/CommonScreenRenderGraph.cs`
> SHA256：`B43715E043B157E1F0CF99C3D78012AEC04B83C4C02BE3EDE017F597982385DE`
> 代码行数：394

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `CommonScreenRenderGraph`。公共 SCREEN 的渲染图仍核对图形后端、相机及着色器变体。专属资源另行核对。

## 2026-12-17 Steam 1.5 首轮

新管线移除旧后处理入口。本轮仅在绘制输入处跳过未验证效果并提示，保留谱面事件、时长及音符。空素材列表不能通过文件校验，退出仍清理提示和资源。
