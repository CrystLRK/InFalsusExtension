# HudDrawCopy.cs

> 源码：`InFalsusChartExt/Features/SceneControl/HudDrawCopy.cs`
> SHA256：`5C46FD4C6B02723357298AAEF927FA2798527EB3D16726832940E7E437EE0531`
> 代码行数：133

## 2026-12-13 HUD、自由地键和自动游玩

保留原网格、图层、贴图与属性块。图层按 _Color.a，FastText 复制当前 112 字节参数行并调整两端和描边透明度。副本失效保留原绘制，释放时恢复源渲染状态并销毁缓冲。
