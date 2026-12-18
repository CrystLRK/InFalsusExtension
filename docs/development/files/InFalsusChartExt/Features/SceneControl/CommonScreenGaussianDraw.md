# CommonScreenGaussianDraw.cs

> 源码：`InFalsusChartExt/Features/SceneControl/CommonScreenGaussianDraw.cs`
> SHA256：`175E49AB389028D29A3487C1824AD1A25ED18896565547198D5246FFB03E53DC`
> 代码行数：151

## 2026-12-17 Steam 1.5 首轮

新管线移除旧后处理入口。本轮仅在绘制输入处跳过未验证效果并提示，保留谱面事件、时长及音符。空素材列表不能通过文件校验，退出仍清理提示和资源。

## 2026-12-18 天空区底色与 SCREEN

新版从 mipPyramid、mipMaterials 取当前图上下采样句柄和材质，保留预过滤、水平垂直模糊、升采样及代次保护，执行完释放临时引用。 复测 PRISM 四档、倒退、切谱和关闭。
