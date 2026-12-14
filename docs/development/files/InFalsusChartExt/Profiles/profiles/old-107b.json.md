# old-107b.json

> 源码：`InFalsusExtension/InFalsusChartExt/Profiles/profiles/old-107b.json`
> SHA256：`F302173A37C6C2DB5F3D6B871FAB8EB7FF4D604ABF855CA2D64EDA0F5511750F`
> 代码行数：945

## 当前职责与入口

当前1.0.7b profile新增difficultyAvailability Game.Data/_K._NH._UoA，参数DataAccess,SongInfo&,ChartDifficultyFlag,_nH，返回_Bh，RVA4C9B90及实际前导字节；仅CustomDifficultyUnlock能力使用。不改old-105，完整复制体另按body SHA核准入。两loader按既有类型名映射解析，未知组合不安装。

## 所有权、边界和验证

仅本轮明确自制目标使用新路径；普通对象维持原入口。数据、输入输出、状态及生命周期见上述职责。源码绑定检查、双加载器构建、原生完整复制体重定位与字体恢复专项记录在output/candidates/20261201_disk_font_availability。用户中文流程见internal-docs/测试_大曲包字体恢复与自制可用性_2026-12-01.md。无需重导，原if/base_bpm/正式谱面和成绩不改。回退dev6eaed1be及backups/disk_font_availability_20261201/before，不以离线通过替代实机验收。

## 2026-12-14 版本校验

1.0.7b 沿用原有 21 项能力和 36 个方法目标。verifiedFeatures 显式列出原来在业务代码中检查版本的 20 项。扩展到新版本需逐项验证后再加入对应列表。
