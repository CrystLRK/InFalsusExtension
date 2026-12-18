# TrackPatches.03.HbJudgeListPatch.cs

> 源码：`InFalsusChartExt/Patches/TrackPatches.03.HbJudgeListPatch.cs`
> SHA256：`7DF24FD9C28EB6C2E5381D1B72020484A2FFE12D0CDB453B7A944A9BB51513EA`
> 代码行数：198

## Skynote 当前实现（2026-11-29）

Skynote完整自有视觉/判定生命周期：hb两相仅剔除明确Skynote ID，普通对象列表保持；编译后绑定新运行体，跳过普通GroupedSlots/AutoplayDues以避免地键克隆和自动地面误判。TrackTick调用自有视觉，生命周期按场景/代次释放。视觉按组W(start)排序并二分当前窗口，负速/停速/预卷使用既有IndependentVisualClock；有界自有对象池、纹理/材质/网格所有权，noinput/noclip无原生记录。透明占位PNG作为IFCE.Skynote.png嵌入，不新增用户安装路径；必要音效沿已验证SkyFeedback能力与事件6，只成功时发出。失败限量英文日志，无采样探针。测试映射新判定/编译快照/资源/双加载器、中文用户流程。

## 类型、方法与配置入口

- 第19行：`internal static class HbJudgeListPatch`
- 第24行：`private static bool Prepare() =>`
- 第29行：`private static System.Reflection.MethodBase TargetMethod() =>`
- 第38行：`private static void Prefix(`
- 第83行：`private static void Postfix(`

## 2026-12-10 回放定位与 SETCOLOR

本回放预览成功准备时，只清 Track._QnA 的绘制长度，判定列表继续原流程。

## 2026-12-14 本轮变更与验证

_hb 判定相即使只有无轨键也会过滤。生成相仍由独立视觉持有，回放清理保持。验证纯界外与混合谱。

## 2026-12-14 启动映射

游戏引用改用编译别名或查找标识。保留原业务入口、控制流、对象所有权和回收时机。

本文件涉及的标识为 `IfceRef0001`, `IfceRef0008`, `IfceRef0030`, `IfceRef0333`。编译对照见 Binding/CompilerNames.json。实际成员按所属程序集与签名独立映射，逐帧沿用强类型调用。

验证覆盖两版 Melon 与 Steam Bep 的离线绑定。用户实机按同一 DLL 验收流程执行，离线结果不代表游戏通过。

## 2026-12-18 本机临时性能诊断（仅 IFCE_LOCAL_PROBE + BEPINEX + LAYER_CANVAS，复测后撤下）

Prefix 与 Postfix 各有独立作用域，包含提前返回，不覆盖中间的原版方法，不改原有列表或阶段。核对游玩时两路计数和耗时。
