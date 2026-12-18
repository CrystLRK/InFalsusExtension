# SkyColorMaterials.cs

> 源码：`InFalsusChartExt/Features/SkyArea/SkyColorMaterials.cs`
> SHA256：`FDB0ED45B3E41567047C1D755C4CC085BACC9F3FF60B6D53E36BF0243ACE1D2B`
> 代码行数：512

## 2026-12-14 版本校验

版本准入改读已选 Profile 的 `SkyColorMaterials`。保留 D3D11、SkyArea 着色器、材质属性及通道验证。

## 2026-12-17 Steam 1.5 首轮

新 Unity 包装器改用 Object.MarshalledUnityObject.Unmarshal 取回已加载的对象。保留类型、有效性检查及资源清理。

## 2026-12-18 天空区光纹总开关

普通与 Signed 按名分别校验，同一代共用一次内存加载。普通正文仅在关闭 glow 时切换。自绘使用已有克隆，原生尾段按渲染器和音符核对，复制当帧原属性，归还时核对当前材质，避免覆盖新所有者。缺失 Forward 时拒绝对应分支。Reset 先恢复所有绑定，再卸载资源。
