# TrackPatches.01.TrackTickPatch.cs

> 源码：`InFalsusChartExt/Patches/TrackPatches.01.TrackTickPatch.cs`
> SHA256：`BC488A5399181E5AA9C6FB60FF03FE1096616E57E89363FE3ED9CF60F0867CDB`
> 代码行数：131

## Skynote 当前实现（2026-11-29）

Skynote完整自有视觉/判定生命周期：hb两相仅剔除明确Skynote ID，普通对象列表保持；编译后绑定新运行体，跳过普通GroupedSlots/AutoplayDues以避免地键克隆和自动地面误判。TrackTick调用自有视觉，生命周期按场景/代次释放。视觉按组W(start)排序并二分当前窗口，负速/停速/预卷使用既有IndependentVisualClock；有界自有对象池、纹理/材质/网格所有权，noinput/noclip无原生记录。透明占位PNG作为IFCE.Skynote.png嵌入，不新增用户安装路径；必要音效沿已验证SkyFeedback能力与事件6，只成功时发出。失败限量英文日志，无采样探针。测试映射新判定/编译快照/资源/双加载器、中文用户流程。

## 类型、方法与配置入口

- 第11行：`internal static class TrackTickPatch`
- 第14行：`private static bool Prepare() =>`
- 第18行：`private static System.Reflection.MethodBase TargetMethod()`
- 第25行：`private static void Prefix(`
- 第45行：`private static void Postfix(Il2Cppifapp.Game.Scenes.Game.Track __instance)`

Track.Update 前释放上一Hold 租约，原反馈与条体准备结束后接自有目标画面。

现有前置释放上一帧的原生天空画面租约。后置第一步在还原 RuntimeLead 之前读取本帧原生天空及括号租约，接近末尾时使用当前颜色与材质提交目标组的独立输出。运行时未增加原生 Hook。

## 2026-12-10 回放定位与 SETCOLOR

在归属本回放的 Track 中交接音符预览，背景、文字、轨道和装饰仍使用当前阶段。

## 2026-12-11 练习与存取区间

练习模式按当前会话与谱面身份接线，详细状态见本轮实施记录。

## 2026-12-12 练习与回放游标、预览表演

核当前 Track 的预览输出后设置本次呈现时间，退出时清理。接入小节线、场景演出和独立 Arc。

## 2026-12-12 练习预览与继续原局

Present 在预览时先按选时刷新小节线，再由 SceneControlRuntime.Tick 绑定轨道与轨道透明度，随后求值 SCREEN，避免首次预览时没有所属轨道。沿用原作用域与 finally 清理。验证首次选点、回拖与恢复。

## 2026-12-12 练习区间、流速与可达分

预览传入全曲视图，播放传入练习实例提供的区间。只有当前倍速练习记录本次轨道更新前后的耗时。

## 2026-12-12 练习控制四项反馈修订

沿用现有入口，在轨道更新前归还上次练习侧轨属性，SceneControl 更新后提交本局侧轨显示。原生 Hold 继续使用现有呈现阶段。未增加全局挂钩。

## 2026-12-14 回放末判与分段采样

PrepareTrack 保持前置准备顺序。Prefix 和 Postfix 分隔 Track 夹层，保留原练习计时。Present 细分背景、普通长条及天空捕获、颜色与表现，剩余部分为父项减这些子项。验证预览与正常调用顺序、漏后置。

## 2026-12-14 性能优化收尾

移除普通局临时夹层计时，恢复采样前的 Prefix 与 Postfix 状态和顺序。原练习统计及回放判定收据保留。验证双版方法调用及练习预览。

## 2026-12-18 本机临时性能诊断（仅 IFCE_LOCAL_PROBE + BEPINEX + LAYER_CANVAS，复测后撤下）

Prefix、Postfix 单独计时，不跨原版，Present 独立统计并扣除 NormalEdges、NoInput 两个入口。预览条件和轨道原对象不变。核对普通 Auto 和菜单空闲的计数差异。
