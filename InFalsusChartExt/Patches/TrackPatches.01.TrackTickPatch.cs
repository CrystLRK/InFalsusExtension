using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace InFalsusChartExt
{

    [HarmonyPatch]
    internal static class TrackTickPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() =>
            NativePatchTargetResolver.IsAvailable("trackUpdate");

        [HarmonyTargetMethod]
        private static System.Reflection.MethodBase TargetMethod()
        {
            return NativePatchTargetResolver.ResolveHarmony(
                "trackUpdate");
        }

        [HarmonyPrefix]
        private static void Prefix(
            Il2Cppifapp.Game.Scenes.Game.Track __instance, out long __state)
        {
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using var probeScope = new FrameProbe.Scope(FrameProbe.Part.TrackBefore);
#endif
            __state = PracticeRuntime.TrackMetrics(__instance) != null ? PracticeRateMetrics.Timestamp() : 0;
            PracticeRuntime.ScrollFor(__instance)?.RestoreLanes();
            NativeSkyGroupVisualRuntime.BeginFrame(__instance);
            OrdinaryHoldVisualRuntime.BeginFrame(__instance);
            ReplayNativeWatch.PrepareTrackFrame(__instance);
            PracticeRuntime.PreparePreviewFrame(__instance);
            // Track.Update renders the native notes. Hide grouped taps for
            // this render pass; the judge list prefix restores type 1 before
            // judgement. Leaving the restore at the end of the frame made the
            // native body visible again on the next frame.
            if (TimingGroupRuntime.Active)
            {
                TimingGroupVisualRuntime.ApplyFlip(
                    true,
                    __instance != null
                        ? __instance.Pointer
                        : IntPtr.Zero);
            }
        }

        [HarmonyPostfix]
        private static void Postfix(Il2Cppifapp.Game.Scenes.Game.Track __instance, long __state)
        {
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using var probeScope = new FrameProbe.Scope(FrameProbe.Part.TrackAfter);
#endif
            var presentation = ReplayNativeWatch.PreviewForTrack(__instance) ?? PracticeRuntime.PreviewForTrack(__instance);
            TimingGroupRuntime.SetPresentationPreview(presentation);
            try
            {
                Present(__instance, presentation);
            }
            finally
            {
                TimingGroupRuntime.SetPresentationPreview(null);
                if (__state != 0) PracticeRuntime.TrackMetrics(__instance)?.Track.Add(__state);
            }
        }

        private static void Present(Il2Cppifapp.Game.Scenes.Game.Track __instance, ReplaySeekPreview presentation)
        {
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using var probeScope = new FrameProbe.Scope(FrameProbe.Part.Present);
#endif
            bool preview = presentation != null;
            NativeSkyGroupVisualRuntime.Capture(__instance);
            TrackMoveRuntime.Tick(__instance);
            if (preview) presentation.PresentMeasureLines();
            SceneControlRuntime.Tick(__instance);
            PracticeRuntime.PresentScroll(__instance);
            // Tick binds the screen owner and initializes the current chart timeline.
            if (preview) SceneScreenRuntime.Tick(presentation.PresentationMs);
            SkyColorRuntime.Tick(__instance);
            BackgroundSkin.Tick();
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.NoInput))
#endif
            if (!preview) TimingNoInputSkyVisualRuntime.Tick(__instance);
            LineVisualRuntime.Tick(__instance, preview ? null : PracticeRuntime.LineRange(__instance));
            ArcVisualRuntime.Tick(__instance, presentation?.Arcs);
            if (!preview)
            {
                VisualNoteRuntime.Tick(__instance);
                Flick3DVisualRuntime.Tick(__instance);
                SkynoteVisualRuntime.Tick(__instance);
            }
            // 负速长条窗口叠在 timinggroup 的 _IA 事务之上：必须先还原
            // 我们保存的“已 warp 值”，再让 TimingGroupRuntime 还原真值。
            NegativeSpeedVisualRuntime.RestoreSkyWarp();
            TimingGroupRuntime.Restore();
            if (!preview)
            {
                OrdinaryHoldVisualRuntime.Present(__instance);
                TimingGroupVisualRuntime.Tick(__instance);
                NegativeSpeedVisualRuntime.Tick(__instance);
                NegativeFlickVisualRuntime.Tick(__instance);
            }
            ShowTextRuntime.EnsureLoaded();
            // JudgeListFilter disabled for now: the game rebuilds the judge list every
            // frame after this postfix, so the strip does not reliably precede the
            // judge tick. The filter will be re-attached at the list's source instead.
            if (!preview) BombSkinRuntime.Tick(__instance);
            AudioOffsetRuntime.Tick();
            HideGroupSkyColorRuntime.Tick(__instance);
#if IFCE_LOCAL_PROBE && BEPINEX && LAYER_CANVAS
            using (new FrameProbe.Scope(FrameProbe.Part.NormalEdges))
#endif
            NormalSkyInternalEdgeRuntime.Tick(__instance);
            if (!preview)
            {
                SkyBlockVisualRuntime.Tick(__instance);
                SkyBlockLineGlowRuntime.Tick(__instance);
                NativeSkyGroupVisualRuntime.Present(__instance);
            }
            IndependentVisualTypeFlip.Apply(false);
            ReplayNativeWatch.PublishTrackFrame(__instance, preview);
            PracticeRuntime.PublishPreviewFrame(__instance, preview);
        }
    }

}
