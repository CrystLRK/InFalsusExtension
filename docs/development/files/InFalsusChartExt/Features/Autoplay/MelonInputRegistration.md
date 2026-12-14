# MelonInputRegistration.cs

> 源码：`InFalsusChartExt/Features/Autoplay/MelonInputRegistration.cs`
> SHA256：`F879254A889E78642274FE29087E6174558720094BEA6ECB1E76762FBBD2BF0C`
> 代码行数：71

## 2026-12-14 本轮变更与验证

Register<T> 按接收器隔离首次尝试。内存载入的模组没有文件路径，注册前直接按原程序集名查询会触发空路径异常。WithSignatureTypes 先建立可卸载的局部类型转发，再在同步注册范围内核对实际包装类型。设置只解析 UIButton，练习、回放和 ENGINE 只解析 CurrentKeyboardModifiersState 与 InputReceiverMouseButton。核对通过后调用原注册回调一次，退出或异常均恢复上下文并卸载转发。保留首次失败记录和重复注册保护。

离线验证要使用实际绑定后的内存模板，在两个版本分别检查类型身份、回调次数、异常传播及退出清理。实际悬停与点击仍需进游戏验证。仅在接收器首次注册时分配，无逐帧反射，不改变 BepInEx。
