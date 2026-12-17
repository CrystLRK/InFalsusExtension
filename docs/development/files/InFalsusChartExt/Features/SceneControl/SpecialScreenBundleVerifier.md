# SpecialScreenBundleVerifier.cs

> 源码：`InFalsusChartExt/Features/SceneControl/SpecialScreenBundleVerifier.cs`
> SHA256：`6918C0870C903F7EB77C7AA01B7BEFC4B84891AD791864DD658BEC61CD435CD0`
> 代码行数：75

## 2026-12-17 Steam 1.5 首轮

新管线移除旧后处理入口。本轮仅在绘制输入处跳过未验证效果并提示，保留谱面事件、时长及音符。空素材列表不能通过文件校验，退出仍清理提示和资源。
