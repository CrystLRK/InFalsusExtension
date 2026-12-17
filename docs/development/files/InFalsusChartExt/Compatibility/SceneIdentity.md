# SceneIdentity.cs

> 源码：`InFalsusChartExt/Compatibility/SceneIdentity.cs`
> SHA256：`6B1E4AAD93506081EA6368B0C84C8DC51AF20F8E0F63CE3B71F5FDC7B13E43B8`
> 代码行数：21

## 2026-12-17 曲目列表、场景身份与失败提示

IdentityKey 从 Scene 读取完整值，不保留对象。新模板直读 m_Value.m_rawData，旧模板读取原 handle。通过高位不同的场景键、退出重入与实际绑定 IL 验证。
