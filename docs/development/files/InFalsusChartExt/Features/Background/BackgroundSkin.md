# BackgroundSkin.cs

> 源码：`InFalsusChartExt/Features/Background/BackgroundSkin.cs`
> SHA256：`133D9D9D0AEFBE07685C2F6BBDE3642A6B1CA4E427FD363A0C0993905AA2A265`
> 代码行数：1231

按显式背景素材自动加载。原素材查询、渲染路径、重载与释放继续使用现有生命周期。

PNG 与局内 MP4 共用等比铺满、顶部对齐。视频在独立材质和有效首帧准备好后发布，重载和退场先恢复画幅与材质。

## 2026-12-10 回放定位与 SETCOLOR

暴露已归属当前谱面的解码器供回放定位取得相位。
