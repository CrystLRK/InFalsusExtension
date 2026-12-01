# CustomDifficultyAvailabilityPatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/CustomDifficultyAvailabilityPatch.cs`
> SHA256：`8CC8F34768809E9DB937E2F0638C09DED58C954D04FE193F5FEBD6E63EBB7F08`
> 代码行数：76

## 当前职责与入口

新增profile校验_UoA分流。仅当前自制存在已验证难度才调用完整owned复制体；缺失/坏难度返回不可用0，官谱调用原trampoline。安装先建完整复制体再Attach；Gate串行安装/查询/卸载，释放等待已进入查询结束；卸载前已派发回调改调恢复原入口，固定委托保留。仅mod卸载才释放，不随曲切换。诊断限3次，未知profile不安装。新增原生接入已在修订定稿报备。

## 所有权、边界和验证

仅本轮明确自制目标使用新路径；普通对象维持原入口。数据、输入输出、状态及生命周期见上述职责。源码绑定检查、双加载器构建、原生完整复制体重定位与字体恢复专项记录在output/candidates/20261201_disk_font_availability。用户中文流程见internal-docs/测试_大曲包字体恢复与自制可用性_2026-12-01.md。无需重导，原if/base_bpm/正式谱面和成绩不改。回退dev6eaed1be及backups/disk_font_availability_20261201/before，不以离线通过替代实机验收。
