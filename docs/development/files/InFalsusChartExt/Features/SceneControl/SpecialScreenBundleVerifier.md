# SpecialScreenBundleVerifier.cs

> 源码：`InFalsusChartExt/Features/SceneControl/SpecialScreenBundleVerifier.cs`
> SHA256：`22AB2496744672A54B37C8F18EA1A5FABA59D1BD77241EAEC76AA8E8D6F4E3BF`
> 代码行数：116

## 2026-12-17 Steam 1.5 首轮

新管线移除旧后处理入口。本轮仅在绘制输入处跳过未验证效果并提示，保留谱面事件、时长及音符。空素材列表不能通过文件校验，退出仍清理提示和资源。

## 2026-12-18 天空区底色与 SCREEN

VerifyGroups 后台按目录与包名、摘要缓存校验，失败映射到全部依赖来源。只用本机文件，取消后不发布。隔离副本验证缺损。 复测 PRISM 四档、倒退、切谱和关闭。
