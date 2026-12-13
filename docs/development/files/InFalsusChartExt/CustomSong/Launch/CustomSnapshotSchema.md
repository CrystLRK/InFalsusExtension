# CustomSnapshotSchema.cs

> 源码：`InFalsusChartExt/CustomSong/Launch/CustomSnapshotSchema.cs`
> SHA256：`A2F25D631AE4520EB247FC73B6A9A3AF2336EE45042DFB9480FD434F0409DB52`
> 代码行数：46

## Skynote 当前实现（2026-11-29）

新SkynotePlan/Descriptor与Ingress字段加入闭合快照白名单，字段按Ordinal名称排序，满足真实Schema.Register要求。每局独立List/HashSet/描述符，无原生运行指针；测试覆盖真实Freeze→两次Instantiate→一局修改/Dispose→重进互不影响。其它实体字段/原算法保持，性能只新目标有界图数据。

## 类型、方法与配置入口

- 第6行：`internal static class CustomSnapshotSchema`
- 第8行：`internal static readonly Dictionary<Type, string[]> Fields = new()`

## 2026-11-30 本轮变更

数据流自查发现新VisualY必须加入闭合快照Schema，已先补源码前像再加入Ordinal字段清单；否则启动Freeze会拒绝新字段。只新增float数据，不持有Unity/运行指针，保证每局/重载独立高度；完整真实Freeze/Instantiate回归待执行，普通类型Schema不变。

## 2026-11-30 本轮变更

交付前按仓库文本合同规范化换行并重新绑定源码SHA/行数，逻辑不变；此前各项结论保留，待最终构建与冻结输入核对。

## 2026-12-10 回放定位与 SETCOLOR

缩写快照中的 SETCOLOR 色格式和两个独立显示开关一同往返。

## 2026-12-13 启动立绘、时间组和连续渲染

登记角度结构两个布尔字段，避免重入后丢失。
