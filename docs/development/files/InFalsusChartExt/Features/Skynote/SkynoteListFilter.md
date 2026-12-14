# SkynoteListFilter.cs

> 源码：`InFalsusExtension/InFalsusChartExt/Features/Skynote/SkynoteListFilter.cs`
> SHA256：`BF5A03FDC5A01766E07CB9AFE61717C31D63802A06D553FAA0B54B462F4927F4`
> 代码行数：40

## 当前职责与入口（四项修复）

仅当前源身份已核实的自有Skynote载体从原生列表剔除，不借旧plan或共享刷新缓存。

入口：Strip；SkynoteRuntime.OwnedPlan、SideView。

## 状态、所有权和性能

每次实际view长度内检查位置，无越界读取；过滤不修改源音符或普通对象。

## 原生与测试边界

F02/T04-T05；47绑定/过滤检查。本轮只引用已核当前1.0.7b ABI/资产；没有把模拟、静态或双构建当实机通过。修改前像backups/skynote_tap_fixes_20261130，安全60825A91/完整资产保持。

## 既有设计与历史记录

以下涉及被本轮替代的入口/状态/资源准备时，以上面的现行合同为准；旧细节仅供追溯。

## Skynote 当前实现（2026-11-29）

Skynote完整自有视觉/判定生命周期：hb两相仅剔除明确Skynote ID，普通对象列表保持；编译后绑定新运行体，跳过普通GroupedSlots/AutoplayDues以避免地键克隆和自动地面误判。TrackTick调用自有视觉，生命周期按场景/代次释放。视觉按组W(start)排序并二分当前窗口，负速/停速/预卷使用既有IndependentVisualClock；有界自有对象池、纹理/材质/网格所有权，noinput/noclip无原生记录。透明占位PNG作为IFCE.Skynote.png嵌入，不新增用户安装路径；必要音效沿已验证SkyFeedback能力与事件6，只成功时发出。失败限量英文日志，无采样探针。测试映射新判定/编译快照/资源/双加载器、中文用户流程。

## 类型、方法与配置入口

- 第7行：`internal static class SkynoteListFilter`
- 第9行：`internal static void Strip(Il2CppSystem.Collections.Generic.Dictionary<`

## 2026-11-30 四项修复实施

F02：只过滤已核当前编译源的Skynote载体，使用该绑定side视图并校验索引上界；不按过期全局plan或滞后共享刷新指针剔除异谱同ID。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0008`, `IfceRef0030`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。
