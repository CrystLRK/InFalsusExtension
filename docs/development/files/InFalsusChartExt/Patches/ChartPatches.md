# ChartPatches.cs

> 源码：`InFalsusChartExt/Patches/ChartPatches.cs`
> SHA256：`16CBF5DF75D8ADEABA9306645C315A1EB372762226DE79303EA0D095A101E7A6`
> 代码行数：1585

## 2026-12-01 当前三项统一修订

清谱入口仅IsCustomChartKey且新自有frame时，在Sky别名后调用OwnedHoldRuntimeGroups并将变化计入ReplaceEncodedSpan条件；原版clean旁路。真实扩展最终输出在Encode前执行相同独立函数。原生编译器/音效/判定记录写入器不改，无新增Harmony目标。

以下旧窗口/旧入口细节仅作历史，当前以本节为准。


## 当前职责与入口（四项修复）

既有Mod解析完成边界登记Skynote来源，编译Prefix观察自有序号，Postfix在分类前准入并传实际player。

入口：ChartParsePatch.TransformSpan；ChartCompilePatch.Prefix/Postfix。

## 状态、所有权和性能

不增加原生Hook，不修改原方法/返回值或其它表算法；既有普通路径保持。旧解析只额外有界来源比较；自有CustomSong走原生列表身份。

## 原生与测试边界

F02/T04-T06；源ABI/47绑定与4曲生产编译；端到端实机待用户。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## Skynote 当前实现（2026-11-29）

Skynote入口/计划提取、原生分区和启动冻结的完整接入。新标记优先保留供独立Plan严格验证；混合Bomb+Skynote标记不能先被旧Bomb剥位后伪装合法，须拒绝，避免两判定所有者分享记录。新音符天空几何独立保存，正常载体固定lane1/width1，noinput/noclip无原生记录；分区映射与组起点完整，启动图与每局实例转交计划。编译后跳过普通GroupedSlots/AutoplayDues并绑定目标运行体。普通无新标记路径保持。测试为源码真实编译/非法混合标记/单记录/快照/三首计数及双loader。

## 类型、方法与配置入口

- 第19行：`internal static class ChartParsePatch`
- 第22行：`private static readonly System.Collections.Generic.List<object> PinnedArrays = new System.Collections.Generic.List<object>();`
- 第26行：`private sealed class GabCallScope`
- 第32行：`private static bool Prepare() =>`
- 第36行：`private static System.Reflection.MethodBase TargetMethod() =>`
- 第40行：`private static void Prefix(ref Il2CppSystem.ReadOnlySpan<byte> __0, string __1, out GabCallScope __state)`
- 第48行：`private static void Postfix(GabCallScope __state)`
- 第52行：`private static Exception Finalizer(Exception __exception, GabCallScope __state)`
- 第60行：`internal static void HookPostfix(ref Il2CppSystem.ReadOnlySpan<byte> __0, ref string __1)`
- 第63行：`internal static void TransformSpan(ref Il2CppSystem.ReadOnlySpan<byte> span, string key, string source)`
- 第884行：`private static void NormalizeGlobalNegativeBpm(`
- 第956行：`private static bool IsCustomChartKey(string key)`
- 第975行：`private static void CaptureGlobalSpeedEvents(`
- 第997行：`private static int CompareTimeAndOrder(`
- 第1004行：`private static int CompareTimeAndOrder(`
- 第1011行：`private static int CompareTimeAndOrder(`
- 第1018行：`private static int CompareTimeAndOrder(`
- 第1025行：`private static int CompareTimeAndOrder(`
- 第1032行：`private static int CompareTimeAndOrder(`
- 第1039行：`private static int CompareTimeAndOrder(`
- 第1046行：`private static float ReadLineFraction(`
- 第1056行：`private static List<long> AddNegativeSkyVisuals(`
- 第1089行：`private static bool HasNegativeSpeed(`
- 第1132行：`private static int CompareTimeAndOrder(`
- 第1139行：`private static int CompareTimeAndOrder(`
- 第1151行：`private static void ReplaceEncodedSpan(`
- 第1166行：`private static void PinSpanArray(object managed)`
- 第1171行：`private static void ReleasePinnedArrays()`
- 第1176行：`private static void EndGabCall(GabCallScope scope)`
- 第1189行：`private static byte[] TryCopy(IntPtr pointer, int length, ref string via, string candidate)`
- 第1206行：`private static string Head(byte[] data)`
- 第1214行：`private static void LogOnce(string source, string key, int length, string head, string status, string extra)`
- 第1229行：`internal static class CompiledRecordWarmup`
- 第1234行：`private static bool Prepare() =>`
- 第1239行：`private static System.Reflection.MethodBase TargetMethod() =>`
- 第1244行：`private static void Prefix(Il2Cppifapp.Game.LogicalNotePlayer __instance)`
- 第1280行：`internal static class ChartCompilePatch`
- 第1285行：`private static bool Prepare() =>`
- 第1290行：`private static System.Reflection.MethodBase TargetMethod() =>`
- 第1295行：`private static void Prefix()`
- 第1310行：`private static void Postfix(Il2Cppifapp.Game.LogicalNotePlayer __instance)`

## 2026-11-30 四项修复实施

F02：既有compile Prefix仅增加自有编译序号观察，Postfix先完成Skynote准入供自有表分类，传实际player防异谱同ID；旧解析入口保存最终encoded来源。原生方法/返回值/其它编译表算法不改，无新原生Hook。

## 1.0.0 分组透明度

Consumes SCN 5 only inside the existing extension record branch. A malformed carrier is discarded in this non-custom transform path.

兼容解析入口消费并忽略目标非法的 HIDEGROUP 和 Alpha 载体，生成隐藏目标索引时只收合法非主组。TRACKDISPLAY、SCREEN 和其它模式的载体沿原分流。

## 2026-12-10 回放定位与 SETCOLOR

受控谱面编译时统一读取 COL 样式和有符号时间。

## 2026-12-12 练习与回放控制改版

既有编译入口把镜像实参交给练习安装作用域核对。非当前练习保留原值，不写原版设置。

## 2026-12-13 HUD、自由地键和自动游玩

常规扩展解析与自制编译共用 HudDisplay.Read 和 FreeGround 分区处理，在本次编译设置镜像方向。

## 2026-12-13 跨侧键初始化

ChartCompilePatch 在原 _Ib 后枚举本代槽位，按键号、类型、起止时刻和主轨内存视图核对跨侧目标。ApplyCrossings 预检全部主轨交集后只恢复 LaneFirst/LaneLast 并回读，失败回滚。临时地址列表不跨编译。验证手动、自动、重开和镜像。

## 2026-12-13 启动立绘、时间组和连续渲染

TGA 对应值进入本局组字典，先锁定练习镜像，在自制模型作用域内执行独立镜像。

## 2026-12-14 本轮变更与验证

编译前撤销旧索引，按本局主轨槽初始化并排除自动输入，验证所有权后发布。验证跨侧轨与界外同谱、密度重建和重复编译。

## 2026-12-14 谱尾保护 · 本轮变更与验证

编译后在当前有效扩展谱中读取原 _Ib 写入的末条判定时间。空判定池排除哨兵。利用现有槽位遍历同时收集 Hold 与 SkyArea 的结束时间，保证分组重建也不会越过已记录的上界。界外键由 OutsideGround 判定，自动输入跳过占位轨。验证 Edge Keys 四档与重编译。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceLookup0150`, `IfceRef0008`, `IfceRef0012`, `IfceRef0021`, `IfceRef0022`, `IfceRef0023`, `IfceRef0024`, `IfceRef0030`, `IfceRef0222`, `IfceRef0223`, `IfceRef0226`, `IfceRef0248`, `IfceRef0249`, `IfceRef0250`, `IfceRef0265`, `IfceRef0267`, `IfceRef0366`, `IfceRef0375`, `IfceRef0376`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-17 天空区、Line 和 SHOWTEXT

负流速 AddNegativeSkyVisuals 先从保留的音符生成独立描述符，随后分配原生运行组别名，保留作者色组。验证折返、全负速、重试及原生载体一致。
