# CustomDifficultyAvailabilityPatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/CustomDifficultyAvailabilityPatch.cs`
> SHA256：`151CE9EA370077AF25602F5C1E052411D909DE8CF58BF34ED7ADAF5863B7D98B`
> 代码行数：139

## 当前职责与入口

新增profile校验_UoA分流。仅当前自制存在已验证难度才调用完整owned复制体；缺失/坏难度返回不可用0，官谱调用原trampoline。安装先建完整复制体再Attach；Gate串行安装/查询/卸载，释放等待已进入查询结束；卸载前已派发回调改调恢复原入口，固定委托保留。仅mod卸载才释放，不随曲切换。诊断限3次，未知profile不安装。新增原生接入已在修订定稿报备。

## 所有权、边界和验证

仅本轮明确自制目标使用新路径；普通对象维持原入口。数据、输入输出、状态及生命周期见上述职责。源码绑定检查、双加载器构建、原生完整复制体重定位与字体恢复专项记录在output/candidates/20261201_disk_font_availability。用户中文流程见internal-docs/测试_大曲包字体恢复与自制可用性_2026-12-01.md。无需重导，原if/base_bpm/正式谱面和成绩不改。回退dev6eaed1be及backups/disk_font_availability_20261201/before，不以离线通过替代实机验收。

## 2026-12-17 曲目列表、场景身份与失败提示

仅 LayerCanvas 以 Profile 验证 visibleSongList，在同步原调用内按线程记录当前 DataAccess，finally 恢复，卸载先解除列表入口。Minimal/ff 仅在此范围内可转到已验证自制谱实际档，再按原有独立副本处理。官谱沿原路径。核对纯高档、真选档、重入和异库。
