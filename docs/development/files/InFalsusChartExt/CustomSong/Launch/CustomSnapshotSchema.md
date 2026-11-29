# CustomSnapshotSchema.cs

> 源码：`InFalsusExtension/InFalsusChartExt/CustomSong/Launch/CustomSnapshotSchema.cs`
> SHA256：`C9799C12094763401844ECC91F23A5589ED8B0BD803084D53FE9D5ED86CFD730`
> 代码行数：46

## Skynote 当前实现（2026-11-29）

新SkynotePlan/Descriptor与Ingress字段加入闭合快照白名单，字段按Ordinal名称排序，满足真实Schema.Register要求。每局独立List/HashSet/描述符，无原生运行指针；测试覆盖真实Freeze→两次Instantiate→一局修改/Dispose→重进互不影响。其它实体字段/原算法保持，性能只新目标有界图数据。

## 类型、方法与配置入口

- 第6行：`internal static class CustomSnapshotSchema`
- 第8行：`internal static readonly Dictionary<Type, string[]> Fields = new()`
