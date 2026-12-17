# NativePatchTargetResolver.cs

> 源码：`InFalsusChartExt/Compatibility/NativePatchTargetResolver.cs`
> SHA256：`95BC1E4E6142B448E26630F0E86B7B77C0BC6743B2989E5BC0706A3BE1777506`
> 代码行数：778

## 2026-12-14 启动映射

Bep 包装命名空间转换去掉共同前缀。保留元数据令牌与签名验证，无令牌时拒绝多解。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 1.5 包内列表、界面与加载页

只给自有 GUID 的原生字符串指针和闭合 Texture2D 方法共同命中的请求提供完成操作。分发单独 Acquire。撤键后归还初始引用，保留无需 Acquire 的独立值副本，确认原操作版本失效才释放自有图。实装运行库不支持 Destroyed 的非 blittable 参数。失败回默认。
