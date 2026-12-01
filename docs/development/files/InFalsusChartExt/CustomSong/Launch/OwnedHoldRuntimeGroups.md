# OwnedHoldRuntimeGroups.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/OwnedHoldRuntimeGroups.cs`
> SHA256：`C1C46E7652344C8BAB3847E5E7FB74251E92FDE4174DA63A26D3123F422FAC72`
> 代码行数：46

## 职责、状态、生命周期与原生边界

Apply为自制谱最终原生载荷的普通Hold隔离运行组，IsHead排除显式0x100 nohead。先预留所有其它物件最终组，再保留不冲突组或分配最小可用非负组；Sky别名之后调用，幂等。不改源谱/时长/事件/判定记录；原生编译器据此恢复独立头判及原头音，不另补音。仅编译时有界HashSet/线性扫描，无帧状态。覆盖纯原生/扩展、跨类型组碰撞、同押、多宽、nohead、重进及每音符计数不变。原生_pb 0x180529B30只按seen选择首记录type1/type3，不决定总数量；实机声音仍待验。

无常驻状态，无资源需要退役；调用范围仅自有自制谱准备，不修改普通原版路径。回退a8daf1c与本轮before-implementation完整前像。
