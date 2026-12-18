# TrackPatches.00.TrackMoveRuntime.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Patches/TrackPatches.00.TrackMoveRuntime.cs`
> SHA256：`B89CC41144FFB089CB66E928089DA2DB3CCDCFD59B34AC12D0A7D4253FC966B3`
> 代码行数：470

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

## 2026-12-18 失效选曲与 TRACKMOVE 临时诊断

1.5 临时诊断 BeforeMove 和 FinishSample 记录有效自制谱的轨道变换前后及 LateTick 同帧相机投影。Snapshot 对照判定线、游标、附件位置与每本地单位像素值，限查末 48 个直接子项、3 个活动判定字。每代最多 12 组，CancelSample 在切歌或失效时取消，不保存原生引用。SampleError 首错停采。验证过渡、回正、重试、无判定字、旧模板不含采样，定位后撤除。

## 2026-12-18 LayerCanvas 字形阴影与判定文字取证

1.5 仅自制谱含 TRACKMOVE 时，在同帧同谱的 SampleLate 由 Snapshot 顺序检查 c2dSceneContainer 最多 128 个直属节点，按 JudgementText 实例计数，最多详记三个活动项的序号、父级、asset 与 burstAsset 变换及状态。记录截断和空通道，不读写判定池，变换尺寸不代表最终像素。每局最多 12 组，失效取消、异常停止。首轮取证后撤除。验证大 EXACT 在前、重排、缺通道、超限与切谱，不改游标和文字跟随。
