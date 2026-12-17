# BepInExValueTypeListBridge.cs

> 源码：`InFalsusChartExt/CustomSong/Install/BepInExValueTypeListBridge.cs`
> SHA256：`D3F00A37AE4AAD6B9A0B61EC8FC38719DFF91184D561EC0BD988BDE2D7532052`
> 代码行数：132

## 职责与复核范围

描述当前包装类型和原生调用边界。复核成员签名、值类型布局、加载器差异及失配拒绝。仅在对应宿主有效时使用，避免逐帧反射。

相关类型包括 BepInExValueTypeListBridge, AddMethods, SetItemMethods。

复核入口包括 Add, SetItem, Invoke, Resolve。
