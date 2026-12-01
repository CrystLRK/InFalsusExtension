# InFalsusChartExt.csproj

> 源码：`InFalsusExtension/InFalsusChartExt/InFalsusChartExt.csproj`
> SHA256：`BE4C7A72694C0A8F2672742F2E4B06FE98E0D54292666CEF9E3FD6B5A6ED7B13`
> 代码行数：166

## 当前职责与入口

同一net6工程双Loader构建，新增Iced编译引用分别来自已有Melon/net6与Bep/core，Private=false，不随发行新增第三方程序集。其余参数、版本、资源与输出保持。复制体在安装事件做固定内存分配，游戏内无逐帧Iced解码。

## 所有权、边界和验证

仅本轮明确自制目标使用新路径；普通对象维持原入口。数据、输入输出、状态及生命周期见上述职责。源码绑定检查、双加载器构建、原生完整复制体重定位与字体恢复专项记录在output/candidates/20261201_disk_font_availability。用户中文流程见internal-docs/测试_大曲包字体恢复与自制可用性_2026-12-01.md。无需重导，原if/base_bpm/正式谱面和成绩不改。回退dev6eaed1be及backups/disk_font_availability_20261201/before，不以离线通过替代实机验收。
