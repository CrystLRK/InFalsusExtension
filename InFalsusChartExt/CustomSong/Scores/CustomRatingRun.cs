using System;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    // One single-use admission per normal custom installation, regardless of replay preferences.
    internal sealed class CustomRatingRun
    {
        private static CustomRatingRun _current;
        private readonly GameScene _scene;
        private readonly CustomChartPlan _chart;
        private readonly long _generation;
        private readonly string _digest;
        private double _end = double.NaN;
        private ReplayNaturalGroundEnd.Candidate _candidate;
        private IntPtr _resultOwner;
        private ulong _playedAt;

        private CustomRatingRun(GameScene scene, CustomChartPlan chart, ValidatedCustomChartBlueprint blueprint)
        {
            _scene = scene;
            _chart = chart;
            _generation = blueprint.LibraryGeneration;
            _digest = blueprint.SourceDigest;
        }

        internal static void Cancel() => _current = null;

        internal static void DiscardUnfinished()
        {
            if (_current?._resultOwner == IntPtr.Zero) Cancel();
        }

        private static void Reject(Exception error)
        {
            Cancel();
            ChartExtMod.Log.Warning("[CustomRating] " + error.Message);
        }

        internal static void Begin(GameScene scene, CustomChartPlan chart)
        {
            Cancel();
            if (!OptionsOverlay.CustomRatingEnabled || chart?.Constant == null) return;
            try
            {
                if (AutoplayRuntime.Mode != AutoplayMode.Off || AutoplayScoreGuard.UsedAutoplayThisChart ||
                    ReplayNativeWatch.OwnsActiveGame || !ReplayNativeGroundReceipt.SupportsCurrentProfile() ||
                    !CustomSongRuntime.TryGetValidatedChart(chart, out var blueprint) ||
                    scene == null || GameScene.IfceRef0034?.Pointer != scene.Pointer) return;
                var payload = GameScene.IfceRef0088;
                if (payload.IfceRef0070.Id.Value != chart.Song.RuntimeSongId || payload.IfceRef0071 != chart.Difficulty ||
                    (byte)payload.IfceRef0117 != 3 || (byte)payload.IfceRef0118 != 0 ||
                    payload.IfceRef0073.underlyingValue != 0 || payload.IfceRef0116.Value != 0) return;
                _current = new CustomRatingRun(scene, chart, blueprint);
            }
            catch (Exception error) { Reject(error); }
        }

        internal static void BeforeJudge(IfceRef0010.IfceRef0026 judge)
        {
            var run = _current;
            if (run == null || run._resultOwner != IntPtr.Zero) return;
            try
            {
                if (AutoplayScoreGuard.UsedAutoplayThisChart || AutoplayRuntime.Enabled ||
                    PracticeRuntime.OwnsNativeGame || ReplayNativeWatch.OwnsActiveGame)
                {
                    Cancel();
                    return;
                }
                if (double.IsNaN(run._end))
                {
                    var player = LogicalNotePlayer.IfceRef0028;
                    if (player == null) return;
                    run._end = player.IfceRef0225;
                }
#if LAYER_CANVAS
                double time = judge.IfceRef0405 * 1000.0;
#else
                double time = judge.IfceRef0084 * 1000.0;
#endif
                if (time >= run._end && judge.Pointer == GameScene.IfceRef0224?.Pointer)
                    ReplayNaturalGroundEnd.TryArm(run._scene, judge, time, out run._candidate);
            }
            catch (Exception error) { Reject(error); }
        }

        internal static void ObserveFrameEnd()
        {
            var run = _current;
            if (run == null || run._resultOwner != IntPtr.Zero || run._candidate.Score == IntPtr.Zero) return;
            try
            {
                if (!ReplayNaturalGroundEnd.TryConfirm(run._scene, GameScene.IfceRef0224, run._candidate, out _))
                    return;
                var owner = run._scene.IfceRef0272;
                if (owner == null || owner.Pointer == IntPtr.Zero || ResultsScene.IfceRef0332?.Pointer != owner.Pointer)
                {
                    Cancel();
                    return;
                }
                run._playedAt = ResultsScene.IfceRef0047.SecondsSinceEpochUtc;
                run._resultOwner = owner.Pointer;
            }
            catch (Exception error) { Reject(error); }
        }

        internal static void Finish()
        {
            var run = _current;
            Cancel();
            if (run == null || run._resultOwner == IntPtr.Zero) return;
            try
            {
                if (AutoplayScoreGuard.UsedAutoplayThisChart || AutoplayRuntime.Enabled ||
                    ReplayNativeWatch.OwnsActiveGame || PracticeRuntime.OwnsNativeGame ||
                    ResultsScene.IfceRef0332?.Pointer != run._resultOwner ||
                    !CustomSongRuntime.TryGetValidatedChart(run._chart, out var blueprint) ||
                    blueprint.LibraryGeneration != run._generation || blueprint.SourceDigest != run._digest) return;
                var final = ResultsScene.IfceRef0047;
                if (final.SongId.Value != run._chart.Song.RuntimeSongId ||
                    final.Difficulty != run._chart.Difficulty || final.SecondsSinceEpochUtc != run._playedAt) return;
                CustomRating.Record(run._chart, run._digest, final.PlayerScore,
                    final.CalculatedPaceValue, (int)final.CalculatedResultClear);
            }
            catch (Exception error) { Reject(error); }
        }
    }
}
