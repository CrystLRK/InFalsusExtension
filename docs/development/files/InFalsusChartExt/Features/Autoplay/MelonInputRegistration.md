# MelonInputRegistration.cs

> 源码：`InFalsusChartExt/Features/Autoplay/MelonInputRegistration.cs`
> SHA256：`0CDCC69B72E4A5BA6A1718A913C2F014B73127D2D66A70BBAE7D65B3AF3326C3`
> 代码行数：76

## 2026-12-14 本轮变更与验证

Register<T> 按接收器隔离首次尝试。WithSignatureTypes 预检 UIButton 或两个 Game.Input 参数。仅同步注册区间通过内存转发解析已有包装器，退出或异常卸载上下文。验证重复进入、预检失败及类型身份，无热帧反射。
