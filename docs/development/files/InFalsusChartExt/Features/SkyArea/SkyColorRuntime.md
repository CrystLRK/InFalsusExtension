# SkyColorRuntime.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyColorRuntime.cs`
> SHA256：`BFB485155F1EFA43A4A94B9C48AB4EEF937C97F2BCEFE84707C13EA194E50CB1`
> 代码行数：944

## 2026-12-13 天空镜像与自动判定

原生池雷区颜色核对 NativeNoteId 和实际自有克隆地址。对象换绑或回收时只恢复仍引用该克隆的材质，防止覆盖复用对象。验证碰雷、避开、退出再进和对象复用。
