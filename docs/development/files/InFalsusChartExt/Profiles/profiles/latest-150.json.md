# latest-150.json

> 源码：`InFalsusChartExt/Profiles/profiles/latest-150.json`
> SHA256：`374CE5319148971D6B9BC54A6A4B9C425CA6788DCD00629CABEAE4E53FCD19E4`
> 代码行数：4232

## 2026-12-17 Steam 1.5 首轮

新增 Steam 双哈希对应的 layerCanvas 配置。BepInEx 609 项，原生入口 36 项。资源哈希按新包，未核实的界面和后处理不授权。旧配置保持原值。

## 2026-12-17 自制曲库启动闪退

ChartMethods 段记录该版本 Game 和 Game.Common 的构造与读谱方法编号、名称和返回枚举。仅与对应游戏及元数据双哈希配套使用。

## 2026-12-17 曲目列表、场景身份与失败提示

visibleSongList 指定 Game.Data 的实例集合写入入口，Availability.listAccessOffset 指向当前 DataAccess。启动时由双哈希、签名、入口与布局限制，验证同一集合构造范围外的实际选档不受影响。
