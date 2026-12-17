# native-profiles.json

> 源码：`InFalsusChartExt/Profiles/native-profiles.json`
> SHA256：`5CE3F8CA7473458683636D1801F91DB662E3430DC552585F4F8CFC0FB62BADF3`
> 代码行数：26

## 2026-12-14 版本校验

共享目录下的版本 2 索引以两项 SHA256 精确选择相对路径。1.0.5 对应 old-105，1.0.7b 对应 old-107b。两加载器同时更新索引与正文，游戏更新后无匹配项时保持禁用。

## 2026-12-17 Steam 1.5 首轮

新增 Steam 双哈希对应的 layerCanvas 配置。BepInEx 609 项，原生入口 36 项。资源哈希按新包，未核实的界面和后处理不授权。旧配置保持原值。

## 2026-12-17 轨道池、HUD 与回放版本提示

gameVersion 只用于 V2 播放失败说明，按两项完整游戏摘要和当前规则匹配。版本未知、重复或缺少标签不能改变原选档和比较结果。
