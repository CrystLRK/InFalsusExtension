# CustomDifficultyUnlockPatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/CustomDifficultyUnlockPatch.cs`
> SHA256：`18E87E49BD02A91FC02FE7379FF40BBB358FFE8C8483ACFA8D687C2EC7090C8E`
> 代码行数：142

## 当前职责与入口

既有_uoA解锁入口维持原实现先执行，仅当前已安装/同ValidatedGeneration计划/运行时ID及BaseName一致且有效难度返回自制已解锁值。去掉ushort负缓存，不写if/Rating/存档。不改普通对象。TryGetOwnedDifficulty同时给新可用性入口提供明确归属。Install/Uninstall绑定新模块；每次仅4槽查询，无全库扫描。

## 所有权、边界和验证

仅本轮明确自制目标使用新路径；普通对象维持原入口。数据、输入输出、状态及生命周期见上述职责。源码绑定检查、双加载器构建、原生完整复制体重定位与字体恢复专项记录在output/candidates/20261201_disk_font_availability。用户中文流程见internal-docs/测试_大曲包字体恢复与自制可用性_2026-12-01.md。无需重导，原if/base_bpm/正式谱面和成绩不改。回退dev6eaed1be及backups/disk_font_availability_20261201/before，不以离线通过替代实机验收。
