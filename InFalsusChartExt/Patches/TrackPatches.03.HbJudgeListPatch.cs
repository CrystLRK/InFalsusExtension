using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace InFalsusChartExt
{

    /// <summary>
    /// `_hb` computes the set of currently active notes; the game calls it once with
    /// Track._QnA (spawner list) and once from inside the judge tick with `_VD._REA`
    /// (judge list) between the list rebuild and the judgement loop. Stripping the
    /// noinput positions here - only when the target is not the spawner list - keeps
    /// the area visible but invisible to the judge, so it never produces judgement
    /// effects, the red "left the area" feedback, or encounter events.
    /// </summary>
    [HarmonyPatch]
    internal static class HbJudgeListPatch
    {
        private static int _errorLogs;

        [HarmonyPrepare]
        private static bool Prepare() =>
            NativePatchTargetResolver.IsAvailable(
                "logicalNotePlayerHb");

        [HarmonyTargetMethod]
        private static System.Reflection.MethodBase TargetMethod() =>
            NativePatchTargetResolver.ResolveHarmony(
                "logicalNotePlayerHb");

        /// <summary>`_hb` 的渲染相调用发生在 Track.Update 顶部、渲染循环之前；本帧渲染数据
        /// （含各音符的 `_Ee`/位置）由 `_hb` 内部就地计算并可能被缓存，所以 timinggroup 的
        /// 时间改写必须放在**前缀**（先改写，再让 `_hb` 计算），而不是后置。
        /// 判定相前缀则兜底还原真实时间（防任何异常路径残留）。</summary>
        [HarmonyPrefix]
        private static void Prefix(
            Il2CppSystem.Collections.Generic.Dictionary<IfceRef0008.IfceRef0030, Il2Cppifapp.Game.Common.UnorderedListVal<int>> __3)
        {
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using var probeScope = new FrameProbe.Scope(FrameProbe.Part.JudgeBefore);
#endif
            try
            {
                SceneControlRuntime.PrepareForFrame(
                    TimingGroupRuntime.CurrentMs());
                if (__3 == null || __3.Pointer == IntPtr.Zero) return;
                Il2Cppifapp.Game.Scenes.Game.Track track = Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
                if (track == null || track.Pointer == IntPtr.Zero) return;
                var spawn = track.IfceRef0333;
                bool spawnPhase = spawn != null &&
                    spawn.Pointer == __3.Pointer;
                bool timingActive = TimingGroupRuntime.Active;
                if (spawnPhase)
                {
                    if (timingActive)
                    {
                        TimingGroupRuntime.ApplyWarp();
                        TimingGroupVisualRuntime.ApplyFlip(
                            true, track.Pointer);
                    }
                    // 负速 SkyArea 只依赖全局 W(t)，不要求谱面存在
                    // timinggroup；这里独立于 timingActive 执行。
                    NegativeSpeedVisualRuntime.ApplySkyWarp();
                }
                else
                {
                    NegativeSpeedVisualRuntime.RestoreSkyWarp();
                    if (timingActive)
                    {
                        TimingGroupRuntime.Restore();
                        TimingGroupVisualRuntime.ApplyFlip(
                            false, track.Pointer);
                    }
                }
                IndependentVisualTypeFlip.Apply(spawnPhase);
            }
            catch
            {
                // 时间改写失败按原时间渲染
            }
        }

        [HarmonyPostfix]
        private static void Postfix(
            Il2CppSystem.Collections.Generic.Dictionary<IfceRef0008.IfceRef0030, Il2Cppifapp.Game.Common.UnorderedListVal<int>> __3)
        {
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using var probeScope = new FrameProbe.Scope(FrameProbe.Part.JudgeAfter);
#endif
            try
            {
                if (__3 == null || __3.Pointer == IntPtr.Zero) return;
                SkynoteListFilter.Strip(__3);
                BombPlan bombPlan =
                    ChartRuntimeContext.IsActive
                        ? ChartRuntimeContext.Current?.Bombs
                        : null;
                bool bombCapability =
                    BuildProfile.Supports(NativeCapability.BombVisual) ||
                    BuildProfile.Supports(NativeCapability.BombJudge);
                bool wantBomb = bombCapability && bombPlan != null &&
                    bombPlan.NativeMembers.Count > 0;
                bool wantTiming =
                    BuildProfile.Supports(NativeCapability.TimingGroup) &&
                    TimingGroupRuntime.Active;
                bool wantSceneControl =
                    BuildProfile.Supports(NativeCapability.SceneControl) &&
                    ChartExtState.SceneControls.Count > 0;
                SkyBlockPlan blockPlan =
                    ChartRuntimeContext.IsActive
                        ? ChartRuntimeContext.Current?.SkyBlocks
                        : null;
                bool wantSkyBlockVisual =
                    BuildProfile.Supports(NativeCapability.SkyBlock) &&
                    blockPlan != null &&
                    blockPlan.VisualMembers.Count > 0;
                bool wantSkyBlockJudge =
                    BuildProfile.Supports(NativeCapability.SkyBlock) &&
                    blockPlan != null &&
                    blockPlan.JudgeMembers.Count > 0;
                bool wantNegative =
                    NegativeSpeedVisualRuntime.Enabled &&
                    ChartExtState.NegativeSpeedSlots.Count > 0;
                var outside = OutsideGround.Current;
                bool wantIndependentVisual =
                    ChartExtState.IndependentNativeVisualIds.Count > 0;
                if (!wantBomb && !wantTiming &&
                    !wantSceneControl && !wantSkyBlockVisual &&
                    !wantSkyBlockJudge && !wantNegative &&
                    !wantIndependentVisual && outside == null) return;
                Il2Cppifapp.Game.Scenes.Game.Track track = Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
                if (track == null || track.Pointer == IntPtr.Zero) return;
                var spawn = track.IfceRef0333;
                bool spawnPhase = spawn != null && spawn.Pointer == __3.Pointer;
                // `_hb` 已用真实 note start 生成完本帧列表。现在再写 timinggroup
                // 的渲染时间，既保留原版生成窗口，又让后面的 Track 渲染循环
                // 使用变速后的位置/长度。
                if (spawnPhase && wantTiming)
                {
                    TimingGroupNativeFlickRuntime.InjectSpawnList(__3);
                    TimingGroupRuntime.ApplyVisualFields();
                }
                if (spawnPhase)
                {
                    // 原生 SkyArea 网格的 Z 跨度取自 note start/end；
                    // 必须在 timinggroup 的字段改写之后覆盖为长条窗口。
                    NegativeSpeedVisualRuntime.ApplyVisualFields();
                }
                if (spawnPhase)
                {
                    SceneControlRuntime.FilterSpawnList(__3);
                    if (wantIndependentVisual)
                        IndependentVisualSpawnFilter.Strip(__3);
                    if (wantTiming)
                    {
                        NegativeFlickVisualRuntime.EnsureChart(track);
                        NegativeFlickVisualRuntime.StripSpawnList(__3);
                    }
                    if (wantNegative)
                        NegativeSpeedVisualRuntime.StripSpawnList(__3);
                }
                if (wantBomb && spawnPhase)
                {
                    BombSpawnWatch.Update(__3);
                    BombRenderListFilter.Strip(__3, bombPlan);
                }
                // timinggroup 的两阶段处理：
                // Prefix 只写 `_IA`，让 `_hb` 继续用真实 note start 判断生成窗口；
                // 上面的 ApplyVisualFields() 再写本帧渲染用的 be/end/_Ee。

                if (!wantSkyBlockVisual &&
                    !wantSkyBlockJudge &&
                    !wantBomb && outside == null)
                    return;
                if (spawnPhase)
                {
                    if (wantSkyBlockVisual)
                        SpawnOrderFilter.StripBlockVisuals(__3);
                    return;
                }
                if (wantSkyBlockJudge || wantBomb || outside != null)
                    JudgeListFilter.Strip(
                        __3, blockPlan, bombPlan, outside);
            }
            catch (Exception e)
            {
                if (_errorLogs < 20) { _errorLogs++; ChartExtMod.Log.Error("[ChartExt] hb strip failed: " + e); }
            }
            finally
            {
                ReplayNativeWatch.FilterReplayTrackBuckets(__3);
            }
        }
    }

}
