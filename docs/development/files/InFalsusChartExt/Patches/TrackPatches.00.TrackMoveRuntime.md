# TrackPatches.00.TrackMoveRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/TrackPatches.00.TrackMoveRuntime.cs`
> SHA256：`2BC6CD3426529FC1B6787F6F771AC713202EBF491FCD165F1EB55D0E3EAA8CBE`
> 代码行数：385

## 职责与拆分性质

轨道运动时间线、捕获/应用/恢复；原会话与静态字段所有权保持。

本轮仅源文件组织和兼容导入，不改业务方法/完整类型token，不新增配置、运行时依赖、原生入口或发行组件。当前物理候选位于output/candidates/20261129_code_split/source。

## 类型与方法

- 第19行：`public static V3 Add(V3 a, V3 b) => new V3 { x = a.x + b.x, y = a.y + b.y, z = a.z + b.z };`
- 第20行：`public static V3 Sub(V3 a, V3 b) => new V3 { x = a.x - b.x, y = a.y - b.y, z = a.z - b.z };`
- 第21行：`public static V3 Lerp(V3 a, V3 b, float t) => new V3 { x = a.x + (b.x - a.x) * t, y = a.y + (b.y - a.y) * t, z = a.z + (b.z - a.z) * t };`
- 第29行：`public static Qt Mul(Qt a, Qt b) => new Qt`
- 第37行：`public static Qt Axis(float ax, float ay, float az, float degrees)`
- 第45行：`public static Qt Euler(float xDeg, float yDeg, float zDeg) =>`
- 第48行：`public static Qt Nlerp(Qt a, Qt b, float t)`
- 第86行：`internal static void Tick(Il2Cppifapp.Game.Scenes.Game.Track track)`
- 第143行：`private static void UpdateTimeline(double nowMs)`
- 第194行：`private static void AdvanceAnimation(double nowMs)`
- 第206行：`internal static void ResetForChartSwitch()`
- 第228行：`private static void DiscardCapture()`
- 第240行：`private static void Capture(Il2Cppifapp.Game.Scenes.Game.Track track)`
- 第262行：`private static void Restore(Il2Cppifapp.Game.Scenes.Game.Track track)`
- 第283行：`private static void Apply(Il2Cppifapp.Game.Scenes.Game.Track track)`
- 第308行：`private static V3 Rotate(V3 v, Qt q)`
- 第324行：`private static V3 Read(UnityEngine.Vector3 v) => new V3 { x = v.x, y = v.y, z = v.z };`
- 第326行：`private static Qt Read(UnityEngine.Quaternion q) => new Qt { x = q.x, y = q.y, z = q.z, w = q.w };`
- 第328行：`private static void Write(Transform t, V3 pos, Qt rot)`

## 生命周期、所有权与原生访问

同原实现。Mod完整类型的私有字段、初始化、Harmony属性及原生临时写入/恢复保持一个所有者；未增删Hook。Converter模型只在模块导入/对象构造时使用，控件由原窗口拥有；媒体、临时目录、后台会话和发布事务没有移动。

## 性能和失败边界

原方法体/算法保持，不新增帧路径、扫描、图复制或第三方依赖。新增Python模块仅一次导入；错误类型由旧路径转出相同对象。失败/退出仍走原流程，不添加独立清理器。

## 对应验证与回退

output/analysis/code_split_20261129中的Roslyn源码token双条件比对、双加载器构建/解析后IL比较、Python AST/身份/pickle比对及既有回归。发行文件只读保留，不以候选重编译哈希相同作为保持行为的证据。回退使用本轮before完整快照与原稳定标签；实机由用户自行验收。

## 2026-12-12 练习与回放游标、预览表演

轨道变换在可用的预览帧走同一表演时间，普通帧保持原取时合同。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0008`, `IfceRef0010`, `IfceRef0024`, `IfceRef0026`, `IfceRef0028`, `IfceRef0084`, `IfceRef0222`, `IfceRef0224`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 Steam 1.5 首轮

按新包装器映射判定时钟，读取秒值并保留调用方的毫秒换算，原有状态和退出清理不变。

## 2026-12-18 判定字首轮取证结束

保留原有时间线推进、轨道应用、回跳和切谱重置。删除三阶段投影、判定字子项扫描、临时引用与计数。任意谱面和重试均不再输出 TrackSample。没有改变游标或判定字的变换。验证含 TRACKMOVE 的自制谱、普通谱、暂停恢复及切谱。

## 2026-12-18 TRACKMOVE 反馈跟随

首次 Capture 保存 JUDGEMENT_LINE 判定平面。Apply 成功后按绝对旋转及位移发布姿态，回正或回跳交还，换轨和切谱清缓存。原轨道计算与时钟不变。
