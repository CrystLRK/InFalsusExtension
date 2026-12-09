# BackgroundSkin.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Background/BackgroundSkin.cs`
> SHA256：`8F3424B51C3CDD10524C9DAF0FF0B507D5B9021950AA265C7E23A8B0EF264DA6`
> 代码行数：1229

按显式背景素材自动加载。原素材查询、渲染路径、重载与释放继续使用现有生命周期。

PNG 与局内 MP4 共用等比铺满、顶部对齐。视频在独立材质和有效首帧准备好后发布，重载和退场先恢复画幅与材质。
