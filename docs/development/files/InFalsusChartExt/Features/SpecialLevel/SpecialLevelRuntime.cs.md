# SpecialLevelRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/SpecialLevel/SpecialLevelRuntime.cs`
> SHA256：`C5DD8BE40192028A714CDE0A87CF005BA18810AD8042653344715FFC5340CA22`
> 代码行数：1199

## 1.0.0 曲包与成绩难度外观

从既有曲包 _qc、_ef 及成绩 _Wm 后置通知独立外观消费者。颜色和原等级文字采用独立回调，既有等级、预览、成绩与解锁继续各走原路线。

## 当前职责与入口

仅自制角标的文本/字体替换。Originals和Applied均绑定Owner与InstanceID，原字体/本地化/文本一次捕获；普通显示与场景退役先恢复，恢复刷新成功才退役；死亡身份删除，不满64清空。1024目标预算停止新准入而保留已有基线。donor跨场景清空，不修改共享字体资产。入口ApplyText/SwapFont/RestoreFont/ResetForScene，生命周期由既有ChartRuntimeLifecycle调用；测试为源码抽取夹具及用户普通/中文切换。

## 所有权、边界和验证

仅本轮明确自制目标使用新路径；普通对象维持原入口。数据、输入输出、状态及生命周期见上述职责。源码绑定检查、双加载器构建、原生完整复制体重定位与字体恢复专项记录在output/candidates/20261201_disk_font_availability。用户中文流程见internal-docs/测试_大曲包字体恢复与自制可用性_2026-12-01.md。无需重导，原if/base_bpm/正式谱面和成绩不改。回退dev6eaed1be及backups/disk_font_availability_20261201/before，不以离线通过替代实机验收。

## 4fc930a 实机反馈修订

现有成绩夹克和曲包卡的原重绑入口，在执行游戏流程前只解开扩展拥有的难度材质覆盖。原难度显示数值与等级横幅保持原入口。
