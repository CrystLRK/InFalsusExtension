# TrackPatches.06.SpawnOrderFilter.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/TrackPatches.06.SpawnOrderFilter.cs`
> SHA256：`19BDF197D9BAEE62CF245F6E41157602C9E63A6590AEE2567A9C19BF7908E6D9`
> 代码行数：143

## 职责与拆分性质

既有生成顺序过滤，输入列表/顺序与恢复保持。

本轮仅源文件组织和兼容导入，不改业务方法/完整类型token，不新增配置、运行时依赖、原生入口或发行组件。当前物理候选位于output/candidates/20261129_code_split/source。

## 类型与方法

- 第15行：`internal static void StripBlockVisuals(`
- 第85行：`internal static void HideNativeTarget(long id)`
- 第99行：`private static void HideNativeTarget(`
- 第114行：`private static void HideNativeTarget(`

## 生命周期、所有权与原生访问

同原实现。Mod完整类型的私有字段、初始化、Harmony属性及原生临时写入/恢复保持一个所有者；未增删Hook。Converter模型只在模块导入/对象构造时使用，控件由原窗口拥有；媒体、临时目录、后台会话和发布事务没有移动。

## 性能和失败边界

原方法体/算法保持，不新增帧路径、扫描、图复制或第三方依赖。新增Python模块仅一次导入；错误类型由旧路径转出相同对象。失败/退出仍走原流程，不添加独立清理器。

## 对应验证与回退

output/analysis/code_split_20261129中的Roslyn源码token双条件比对、双加载器构建/解析后IL比较、Python AST/身份/pickle比对及既有回归。发行文件只读保留，不以候选重编译哈希相同作为保持行为的证据。回退使用本轮before完整快照与原稳定标签；实机由用户自行验收。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0004`, `IfceRef0008`, `IfceRef0030`, `IfceRef0346`, `IfceRef0347`, `IfceRef0348`, `IfceRef0349`, `IfceRef0350`, `IfceRef0351`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
