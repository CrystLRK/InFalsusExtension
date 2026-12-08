# ChartExtMod.cs

> 源码：`InFalsusExtension/InFalsusChartExt/ChartExtMod.cs`
> SHA256：`D19E163A3FC44BEAFBC4D19A500499039F92645C4ACE218D27C3A739E9080361`
> 代码行数：457

## 1.0.0 曲包与成绩难度外观

应用退出和插件卸载均撤回曲包与成绩页持有的原等级前景 RGB，解除对应场景退役回调。

## 1.0.0 普通选曲难度外观

应用退出及插件卸载均退役第 5 项选曲实例上的局部文字覆盖，并解除场景退役回调。其它退出流程保持。

## 1.0.0 本机静态人物立绘

在 BuildProfile 初始化后安装本机静态人物立绘场景事件。退出与卸载解绑，并释放该场景实例所拥有的纹理和材质。入口与自制谱曲库无耦合。

## 1.0.0 自制加载谱师

插件退出时清理自制加载谱师副本。该分支不更换原生退出流程。

## 当前职责与入口（四项修复）

在既有初始化中启动一次异步只读资源核验，其它插件入口/更新/卸载保持。

入口：InitializeRuntime；TrackFadeShaderPolicy.BeginVerification。

## 状态、所有权和性能

固定后台任务完成后仅保留短结果；无游玩帧磁盘哈希、无等待界面。

## 原生与测试边界

F03/T07、40材质事务检查；双构建。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## Skynote 当前实现（2026-11-29）

Skynote首版验收修订版本为0.5.0：MelonInfo与BepInPlugin两处元数据一致。入口初始化/卸载、两加载器生命周期和原有功能顺序不变；Skynote仍经ChartRuntimeLifecycle清理。仅版本标识变化，不涉及Converter1.3.0或用户README。验证映射双条件构建/实际程序集特性读取和用户启动版本确认。

## 本轮LinkPlay兼容生命周期

BuildProfile初始化后安装独立版本比较模块；卸载先移除其AssemblyLoad订阅和专属Harmony补丁。普通初始化/每帧与0.5.0真实属性保持；不直接调用第三方启动。待双构建与组合验证。

完整重载生命周期：CustomSongRuntime.Tick在Installer后推进单请求，Dispose先停协调器再释放Generation/菜单。Mod.OnGUI显示目标事务结果/重启提示。设置入口由AutoplaySettingsOverlay自有按钮提供，不改正常设置/游玩逻辑。T01/T11/T13/T16待实际测试，先不部署。

## 2026-11-30 四项修复实施

F03：现有初始化在BuildProfile后启动只读资产哈希后台任务，非游玩帧I/O，不等待、不改加载器与曲库；固定一次任务由淡出准入消费。

## 预测分 HUD 接入（2026-12-07）

Melon OnLateUpdate 与 BepInEx runtime LateUpdate 调用同一个 ChartExtMod.LateTick；只在普通自由游玩已结算相位由 StandardScoreHud 只读取样。场景卸载或插件卸载销毁自有标签，不触碰原 HUD、结果或保存。

## 1.0.0 本机静态人物立绘

在 BuildProfile 初始化后安装本机静态人物立绘场景事件。退出与卸载解绑，并释放该场景实例所拥有的纹理和材质。入口与自制谱曲库无耦合。

## 1.0.0 自制谱异象片头

将自有异象片头接入既有 IMGUI 和退出回收入口。无持有者时为空调用。

加载器 Tick、OnGUI、失焦、退出及卸载接 PracticeRuntime，练习状态完全位于自己的访问句柄。

## 1.0.0 独立练习

从插件现有的帧更新及界面入口驱动选曲练习与独立尝试。关闭时释放自身输入、画面与音频所有权。

## 1.0.0 版本元数据

MelonLoader 和 BepInEx 均公开 1.0.0 的实际插件版本。
