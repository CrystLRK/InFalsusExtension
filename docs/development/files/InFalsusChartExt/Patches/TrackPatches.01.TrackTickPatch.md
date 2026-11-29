# TrackPatches.01.TrackTickPatch.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/TrackPatches.01.TrackTickPatch.cs`
> SHA256：`427F7AD6C9DC4221FA37F4AF8917DB024C789FC900A07F3CDEE22BAFD9BB8BCB`
> 代码行数：75

## 职责与拆分性质

Track更新的原有Prefix/Postfix入口，调用顺序和Harmony特性保持。

本轮仅源文件组织和兼容导入，不改业务方法/完整类型token，不新增配置、运行时依赖、原生入口或发行组件。当前物理候选位于output/candidates/20261129_code_split/source。

## 类型与方法

- 第14行：`private static bool Prepare() =>`
- 第18行：`private static System.Reflection.MethodBase TargetMethod()`
- 第25行：`private static void Prefix(`
- 第43行：`private static void Postfix(Il2Cppifapp.Game.Scenes.Game.Track __instance)`

## 生命周期、所有权与原生访问

同原实现。Mod完整类型的私有字段、初始化、Harmony属性及原生临时写入/恢复保持一个所有者；未增删Hook。Converter模型只在模块导入/对象构造时使用，控件由原窗口拥有；媒体、临时目录、后台会话和发布事务没有移动。

## 性能和失败边界

原方法体/算法保持，不新增帧路径、扫描、图复制或第三方依赖。新增Python模块仅一次导入；错误类型由旧路径转出相同对象。失败/退出仍走原流程，不添加独立清理器。

## 对应验证与回退

output/analysis/code_split_20261129中的Roslyn源码token双条件比对、双加载器构建/解析后IL比较、Python AST/身份/pickle比对及既有回归。发行文件只读保留，不以候选重编译哈希相同作为保持行为的证据。回退使用本轮before完整快照与原稳定标签；实机由用户自行验收。
