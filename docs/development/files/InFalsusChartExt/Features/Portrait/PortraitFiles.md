# PortraitFiles.cs

> 源码：`InFalsusChartExt/Features/Portrait/PortraitFiles.cs`
> SHA256：`12FF63C5D021E9DDF8B3715A7B8962B29CEED2F16D5D14482F52F4111DC22903`
> 代码行数：220

## 2026-12-13 静态立绘导出与替换

普通文件限定在本地 portraits，角色名来自固定表。Inspect 按受支持构建、导出格式 1、原始尺寸及 PNG SHA256 区分原图、编辑图、缺图、首次 Nia 占位和缺失基准。单图至多 80 MiB。Encode 只收托管 RGBA、路径、角色信息和取消令牌，倒排行、zlib 分块写入非交错 RGBA8 PNG，按块附 CRC。Publish 仅由有效场景主线程执行，原子保存 .ifce-originals.json 后才发布缺图。只允许再次核实的旧占位被覆盖。坏图保护原文件。测试覆盖逐像素读回、跨多个 IDAT、基准损坏、文件竞争、时间戳、原图补回与中断。

## 2026-12-13 启动立绘、时间组和连续渲染

启动按原尺寸核对基准与改图，失败不覆盖。
