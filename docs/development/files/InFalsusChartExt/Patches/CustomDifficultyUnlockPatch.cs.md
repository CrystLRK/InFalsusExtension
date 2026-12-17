# CustomDifficultyUnlockPatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/CustomDifficultyUnlockPatch.cs`
> SHA256：`34EF1C531DB5F688CEB47A424DEFE1BAB551D32896B2CCFE0268B00768E92FA0`
> 代码行数：155

## 当前职责与入口

既有_uoA解锁入口维持原实现先执行，仅当前已安装/同ValidatedGeneration计划/运行时ID及BaseName一致且有效难度返回自制已解锁值。去掉ushort负缓存，不写if/Rating/存档。不改普通对象。TryGetOwnedDifficulty同时给新可用性入口提供明确归属。Install/Uninstall绑定新模块；每次仅4槽查询，无全库扫描。

## 所有权、边界和验证

仅本轮明确自制目标使用新路径；普通对象维持原入口。数据、输入输出、状态及生命周期见上述职责。源码绑定检查、双加载器构建、原生完整复制体重定位与字体恢复专项记录在output/candidates/20261201_disk_font_availability。用户中文流程见internal-docs/测试_大曲包字体恢复与自制可用性_2026-12-01.md。无需重导，原if/base_bpm/正式谱面和成绩不改。回退dev6eaed1be及backups/disk_font_availability_20261201/before，不以离线通过替代实机验收。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0012`, `IfceRef0384`, `IfceRef0385`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 曲目列表、场景身份与失败提示

TryResolveChart 复用当代运行 ID 与 BaseName 校验。列表可取首个验证档，其它入口只取精确命中，缺档返回零。按歌曲最多四档，验证缺失、代次与身份冲突。
