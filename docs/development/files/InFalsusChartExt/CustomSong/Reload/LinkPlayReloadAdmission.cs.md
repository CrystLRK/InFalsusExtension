# LinkPlayReloadAdmission.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Reload/LinkPlayReloadAdmission.cs`
> SHA256：`FDC8FA51E15717BB1FFC55CD1FDD8E12B1E91AA4395FC9A80856E84BC57E191D`
> 代码行数：111

## 2026-11-30 本轮变更

只读LinkPlay准入：缓存结构/属性字段元数据并监听一次程序集加载，不扫描逐帧程序集；None/非onlineRound/无请求/稳定Voting/无SelectionLaunch/排队/难度/倒计时才能通过，Title来源另需waitingRoomMounted。结构未知拒绝，无第三方写接口/退房/Dispose，联机保连仍待双人验收。真实0.3.16字段/属性证据对应原反编译；待独立状态夹具验证。

## 2026-11-30 本轮变更

首轮Melon构建暴露SDK混合引用下匿名AssemblyLoad委托触发NullableAttribute缺失；改沿既有显式OnAssemblyLoad合同，不放宽工程警告或原生引用。并避免注册监听与初始化枚举同时发现同一Assembly误报重复；不同Assembly仍拒绝。此次构建失败已留痕，尚无新DLL交付，重构建待执行。

## 2026-11-30 本轮变更

交付前按仓库文本合同规范化换行并重新绑定源码SHA/行数，逻辑不变；此前各项结论保留，待最终构建与冻结输入核对。
