# NativePatchTargetResolver.cs

> 源码：`InFalsusChartExt/Compatibility/NativePatchTargetResolver.cs`
> SHA256：`99F9D06210ED3287026E47ED81C91DA4C6F545268A7398A2197523F3B6FEBD1D`
> 代码行数：761

## 2026-12-14 启动映射

Bep 包装命名空间转换去掉共同前缀。保留元数据令牌与签名验证，无令牌时拒绝多解。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
