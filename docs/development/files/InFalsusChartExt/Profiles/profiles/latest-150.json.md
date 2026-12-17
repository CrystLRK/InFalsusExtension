# latest-150.json

> 源码：`InFalsusChartExt/Profiles/profiles/latest-150.json`
> SHA256：`8FA742416CFDB70ACC1FA7DA93E72C3274BA2DE60CE0A50FA8BF071D73ACE08B`
> 代码行数：4309

## 2026-12-17 Steam 1.5 首轮

新增 Steam 双哈希对应的 layerCanvas 配置。BepInEx 609 项，原生入口 36 项。资源哈希按新包，未核实的界面和后处理不授权。旧配置保持原值。

## 2026-12-17 自制曲库启动闪退

ChartMethods 段记录该版本 Game 和 Game.Common 的构造与读谱方法编号、名称和返回枚举。仅与对应游戏及元数据双哈希配套使用。

## 2026-12-17 曲目列表、场景身份与失败提示

visibleSongList 指定 Game.Data 的实例集合写入入口，Availability.listAccessOffset 指向当前 DataAccess。启动时由双哈希、签名、入口与布局限制，验证同一集合构造范围外的实际选档不受影响。

## 2026-12-17 1.5 包内列表、界面与加载页

仅新模板补充包内列表入口、设置输入、模态、过渡和街机查询。BepInEx 664 项。保留游戏与元数据双哈希、旧 Profile 及尚未放开的 SCREEN。用三套实装包装接口回绑。

## 2026-12-17 1.5 进谱闪退修复

1.5 移除 IfceLookup0157，保留 IfceRef0131 和 IfceRef0406 正向调用。BepInEx 模板表 663 项。核对生成表及三版投影，旧模板两表不变。配置与 DLL 同步替换。
