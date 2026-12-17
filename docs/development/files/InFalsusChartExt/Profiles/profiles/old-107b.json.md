# old-107b.json

> 源码：`InFalsusExtension/InFalsusChartExt/Profiles/profiles/old-107b.json`
> SHA256：`ED88D6609E17AD8D8A4EEEA7E40459D92FB5CFD06AE3CDA61D123CC724F15287`
> 代码行数：5198

## 当前职责与入口

当前1.0.7b profile新增difficultyAvailability Game.Data/_K._NH._UoA，参数DataAccess,SongInfo&,ChartDifficultyFlag,_nH，返回_Bh，RVA4C9B90及实际前导字节；仅CustomDifficultyUnlock能力使用。不改old-105，完整复制体另按body SHA核准入。两loader按既有类型名映射解析，未知组合不安装。

## 所有权、边界和验证

仅本轮明确自制目标使用新路径；普通对象维持原入口。数据、输入输出、状态及生命周期见上述职责。源码绑定检查、双加载器构建、原生完整复制体重定位与字体恢复专项记录在output/candidates/20261201_disk_font_availability。用户中文流程见internal-docs/测试_大曲包字体恢复与自制可用性_2026-12-01.md。无需重导，原if/base_bpm/正式谱面和成绩不改。回退dev6eaed1be及backups/disk_font_availability_20261201/before，不以离线通过替代实机验收。

## 2026-12-14 版本校验

1.0.7b 沿用原有 21 项能力和 36 个方法目标。verifiedFeatures 显式列出原来在业务代码中检查版本的 20 项。扩展到新版本需逐项验证后再加入对应列表。

## 2026-12-14 启动映射

外部双加载器映射、36 个目标及独立资源和回放配置。保留卡片状态与过场颜色属性，选择五参数难度方法。与旧版共用 DLL，静态候选待实机。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 自制曲库启动闪退

ChartMethods 段记录该版本 Game 和 Game.Common 的构造与读谱方法编号、名称和返回枚举。仅与对应游戏及元数据双哈希配套使用。

## 2026-12-17 轨道池、HUD 与回放版本提示

Track 提供普通和左右 Hold、天空括号、预览两池的字段原名、位置和声明类型。必须匹配该游戏的字段大小写、偏移与闭合类，不允许用全局差值替换。测试确认字段类型、错位拒绝、练习进退和重新预览。
