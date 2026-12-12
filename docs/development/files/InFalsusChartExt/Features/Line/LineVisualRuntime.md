# LineVisualRuntime.cs

> 源码：`InFalsusChartExt/Features/Line/LineVisualRuntime.cs`
> SHA256：`BEAAEA22395C075E9E8859A203A05EA1B8AB1CAA86648B64B8CDE0D11F5FAD52`
> 代码行数：1062

## 现行职责（2026-12-01）

F02：line自有完整owner/实例/谱代次门禁与失效对象退役。

## 入口、数据流、所有权及生命周期

EnsureChart按运行帧/track/parent绑定，旧代owner变化锁旧代；Reusable身份读取失败也退役，Acquire/Release不回用坏对象；CreateVisual部分创建失败销毁本次自有GameObject/Mesh。原几何/积分/裁剪/颜色、全局延迟不变。

## 性能、原生边界与测试映射

T03新旧owner、地址/实例复用、destroyed对象/mesh、Release故障及部分创建退役；沿活集合检查，不增加全场扫描。离线Unity边界模拟，实机另验。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 现行职责（2026-12-01）

F02：line自有对象池完整owner/Unity实例/父级/谱代次准入与失效退役。

## 入口、数据流、所有权及生命周期

EnsureChart绑定ChartRuntimeFrame和track/parent实例；owner变化退役并锁住旧代，等待新代；Acquire/Assigned核GameObject/Mesh/Renderer/Filter存活与父级，Release只有停用成功才回池。全局清理延迟、几何/积分/裁剪/颜色保持。

## 性能、原生边界与测试映射

T03旧owner活对象/销毁回池/Release失败/地址复用/旧代新Track/无line谱；每帧固定owner检查和现有活对象检查，不扫描全场。Unity边界仍需实机，当前仅代码完成。

仅自有扩展路径；不改变正常原生判定/计分/材质/对象池。实际Unity表现待用户，双构建/模拟不代替实机。修改前像backups/console_skynote_finish_20261201/implementation-before。

## 历史（冲突时以现行职责为准）

## 当前职责与入口（四项修复）

原line网格/时钟/色彩/绘制参数保持，只移除无条件透明关键词，改用已核组合准入。

入口：EnsureResources、ResetForChartSwitch；TrackFadeShaderPolicy。

## 状态、所有权和性能

资源验证pending时不创建对象；失败销毁本次自有纹理/材质并负缓存；无有效材质时切谱可重试。

## 原生与测试边界

F03/T07-T08、T11；实际首选Shader空关键词程序证据。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## 2026-11-30 四项修复实施

F03：Line保留原Shader候选与绘制参数，只按当前实际VS/PS组合准入决定透明关键词；首选StenciledUnlitSprite空关键词保持，不无条件开无用/不支持组合。无line语义/网格/速度/外观更改。

## 2026-11-30 四项修复实施

F03自查：后台验证pending在创建纹理/材质前返回；真实创建/准入失败销毁本次自有资源并负缓存至切谱，防重复分配和泄漏。不增加line遮盖或改绘制公式。

## 2026-11-30 四项修复实施

F03自查：仅当无有效共享材质时在切谱清除失败负缓存，已就绪资源仍按原边界复用，避免一次失败永久禁用或每帧重建。

## 2026-12-02 持续数学与编辑链修订

line自有丝带每谱缓存完整ContinuousVisualPath，极值准入包含折返；逐行按authored u计算全部原缓动及横纵坐标，再按W映射纵深。普通消费从原始时间边界起，noclip/既有后方保留不裁，authored结束控制noinput生命周期；零时长保持平面。保留原四边截面/宽度1/100、封口、纹理、材质/染色、透明度及所有者退役流程；不借SkyArea原生网格，不写判定。网格缓冲按路径分配并复用，frame.Scale变化失效更新。测试映射：旧恒速线形/全部缓动、跨速/净零/负速/零时长、noclip/hidegroup、切谱/暂停/重试及带角度组。

第 10 项只在自有 Line 的根和逐作者采样截面提交处变换已有有符号飞行分量。保持每个截面的既有形状与方向、时间窗、分段和 SETCOLOR。平面 line 仅变换根飞行。复用缓存同时比较组飞行轴，零角回到旧网格。普通路径无每顶点旋转；只有非零角的现有网格重建额外平移四点。

组 Alpha 在已证实装 StenciledUnlitSprite、Sprites/Default 的 Line 最终自有属性块提交。先求当前作者配色，再以逻辑 timinggroup 和帧作者时刻采样，乘一次原 Alpha。发布的 D3D11 程序不写深度，零因子无贡献。缓存含因子，复用前重写。旧 Shader fallback 和 Arc 的共享颜色入口各走原办法；无新增资源或 renderer owner。GPU 实机待验。

兼容 Arc 的现有共享材质提交支持带因子的最终 RGBA。只有调用者证实确是本模块已准入 Sprite 材质、且本体和投影均可成对变化时传非中性因子。当前 Line 继续独立逐对象更新缓存。

## 2026-12-10 回放定位与 SETCOLOR

Line 读取同一颜色时间表，六位继承本体不透明度。

## 2026-12-12 练习区间、流速与可达分

在同一代的不可变几何上建立第二个区间索引。整曲预览使用原索引，区间播放只查询完整落入 A/B 的条目。空集仍回收离场对象，切换轨道清理两个索引。
