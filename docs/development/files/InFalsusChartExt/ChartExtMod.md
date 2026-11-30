# ChartExtMod.cs

> 源码：`InFalsusExtension/InFalsusChartExt/ChartExtMod.cs`
> SHA256：`687A939A1F7E240CA3113C918171F9D965C4673FDDD9996E6ED69AF8234DA370`
> 代码行数：426

## Skynote 当前实现（2026-11-29）

Skynote首版验收修订版本为0.5.0：MelonInfo与BepInPlugin两处元数据一致。入口初始化/卸载、两加载器生命周期和原有功能顺序不变；Skynote仍经ChartRuntimeLifecycle清理。仅版本标识变化，不涉及Converter1.3.0或用户README。验证映射双条件构建/实际程序集特性读取和用户启动版本确认。

## 本轮LinkPlay兼容生命周期

BuildProfile初始化后安装独立版本比较模块；卸载先移除其AssemblyLoad订阅和专属Harmony补丁。普通初始化/每帧与0.5.0真实属性保持；不直接调用第三方启动。待双构建与组合验证。

完整重载生命周期：CustomSongRuntime.Tick在Installer后推进单请求，Dispose先停协调器再释放Generation/菜单。Mod.OnGUI显示目标事务结果/重启提示。设置入口由AutoplaySettingsOverlay自有按钮提供，不改正常设置/游玩逻辑。T01/T11/T13/T16待实际测试，先不部署。
