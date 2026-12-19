using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    // The final _Oz can still generate judgments. Verify their classification
    // after _Tz on this frame, never accepting a processed-only timeout fill.
    internal static class ReplayNaturalGroundEnd
    {
        private const int GameScenePhaseOffset = 0x230;
        private const int PlayingPhase = 3;
        private const int EndingPhase = 4;
        private const byte Judging = 2;
        private const byte JudgeEnded = 1;

        internal readonly record struct Candidate(int Frame, IntPtr Scene, IntPtr Judge, IntPtr Compiled,
            IntPtr Score, IntPtr Mode, ReplayCompletionSample Completion, bool Pending);

        internal static bool TryArm(GameScene scene, IfceRef0010.IfceRef0026 judge, double chartTimeMs, out Candidate candidate, ReplayDiagnostics diag = null)
        {
            candidate = default;
            if (diag != null) { diag.Candidate = false; diag.CandidateFailure = "inactive-scene"; }
            if (scene == null || !scene.isActiveAndEnabled) return false;
            if (diag != null) diag.CandidateFailure = "judge-phase";
            if ((byte)IfceRef0010.IfceRef0026.IfceRef0229 != Judging) return false;
            if (diag != null) diag.CandidateFailure = "scene-phase";
            if (Marshal.ReadInt32(scene.Pointer, GameScenePhaseOffset) != PlayingPhase) return false;
            if (diag != null) diag.CandidateFailure = "tally-read";
            if (!TryRead(scene, judge, out var compiled, out var score, out var mode, out double finishTimeMs, out var tally))
                return false;

            diag?.Snapshot(finishTimeMs, tally);
            var completion = new ReplayCompletionSample(chartTimeMs, finishTimeMs, tally);
            bool pending = !ReplayAutoRecording<ReplayConsumedInput>.IncludesEveryJudgment(completion);
            if (pending && !CanAwaitAggregation(completion))
            {
                if (diag != null) diag.CandidateFailure = chartTimeMs < finishTimeMs ? "early-clock" : "counts";
                return false;
            }
            if (diag != null) { diag.Candidate = true; diag.CandidateFailure = pending ? "pending" : "ready"; }
            candidate = new Candidate(Time.frameCount, scene.Pointer, judge.Pointer, compiled, score, mode,
                completion, pending);
            return true;
        }

        private static bool CanAwaitAggregation(in ReplayCompletionSample sample)
        {
            var s = sample.Score;
            return double.IsFinite(sample.ChartTimeMs) && sample.ChartTimeMs >= sample.EarliestEndMs &&
                s.CompiledRecordCount == s.ScoreRecordCount && s.ProcessedRecordCount >= 0 &&
                s.ProcessedRecordCount < s.CompiledRecordCount && s.Classified == s.ProcessedRecordCount &&
                s.ExactEarly >= 0 && s.ExactLate >= 0 && s.NearEarly >= 0 && s.NearLate >= 0 &&
                s.Shiny >= 0 && s.Miss >= 0;
        }

        private static bool MatchesAggregation(in Candidate candidate, in ReplayCompletionSample final)
        {
            var a = candidate.Completion.Score;
            var b = final.Score;
            if (!candidate.Pending) return a == b;
            return a.CompiledRecordCount == b.CompiledRecordCount && a.ScoreRecordCount == b.ScoreRecordCount &&
                b.ExactEarly >= a.ExactEarly && b.ExactLate >= a.ExactLate &&
                b.NearEarly >= a.NearEarly && b.NearLate >= a.NearLate &&
                b.Shiny >= a.Shiny && b.Miss >= a.Miss &&
                b.Classified - a.Classified == (long)b.ProcessedRecordCount - a.ProcessedRecordCount &&
                ReplayAutoRecording<ReplayConsumedInput>.IncludesEveryJudgment(final);
        }

        internal static bool TryConfirm(GameScene scene, IfceRef0010.IfceRef0026 judge, in Candidate candidate,
            out ReplayCompletionSample confirmed, ReplayDiagnostics diag = null)
        {
            confirmed = default;
            string failure = candidate.Score == IntPtr.Zero ? "missing-candidate" :
                candidate.Frame != Time.frameCount ? "different-frame" :
                scene == null || !scene.isActiveAndEnabled ? "inactive-scene" :
                scene.Pointer != candidate.Scene || judge == null || judge.Pointer != candidate.Judge ? "owner" :
                (byte)IfceRef0010.IfceRef0026.IfceRef0229 != JudgeEnded ? "not-ended" :
                Marshal.ReadInt32(scene.Pointer, GameScenePhaseOffset) != EndingPhase ? "scene-phase" : null;
            if (failure == null)
            {
                if (!TryRead(scene, judge, out var compiled, out var score, out var mode, out double end, out var tally))
                    failure = "tally-read";
                else if (compiled != candidate.Compiled || score != candidate.Score || mode != candidate.Mode)
                    failure = "owner";
                else if (end != candidate.Completion.EarliestEndMs)
                    failure = "finish-time";
                else
                {
                    diag?.AfterAggregation(tally);
                    var final = new ReplayCompletionSample(candidate.Completion.ChartTimeMs, end, tally);
                    if (MatchesAggregation(candidate, final)) confirmed = final;
                    else failure = candidate.Pending ? "incomplete-aggregation" : "changed-tally";
                }
            }
            if (diag != null) diag.ConfirmationFailure = failure ?? "ok";
            return failure == null;
        }

        private static bool TryRead(GameScene scene, IfceRef0010.IfceRef0026 judge, out IntPtr compiledOwner,
            out IntPtr scoreOwner,
            out IntPtr modeOwner, out double finishTimeMs, out StandardScoreSnapshot tally)
        {
            compiledOwner = scoreOwner = modeOwner = IntPtr.Zero;
            finishTimeMs = default;
            tally = default;
            var current = GameScene.IfceRef0034;
            var player = LogicalNotePlayer.IfceRef0028;
            if (scene == null || current == null || current.Pointer != scene.Pointer || judge == null ||
                player == null || !player.isActiveAndEnabled || player.gameObject.Pointer != scene.gameObject.Pointer)
                return false;
            var mode = judge.IfceRef0271;
            if (mode == null || IL2CPP.il2cpp_object_get_class(mode.Pointer) !=
#if LAYER_CANVAS
                    Il2CppClassPointerStore<IfceRef0010.IfceRef0408>.NativeClassPtr || mode.IfceRef0001)
#else
                    Il2CppClassPointerStore<IfceRef0010.IfceRef0226>.NativeClassPtr || mode.IfceRef0001)
#endif
                return false;

            var score = judge.IfceRef0270();
            var compiled = player.IfceRef0222;
            finishTimeMs = player.IfceRef0225;
            if (score == null || compiled == null || (byte)score.IfceRef0277 != 3 || score.IfceRef0276 ||
                !double.IsFinite(finishTimeMs) || finishTimeMs < 0 ||
                compiled.IfceRef0267 <= 0 || score.IfceRef0293 != compiled.IfceRef0267)
                return false;

            compiledOwner = compiled.Pointer;
            scoreOwner = score.Pointer;
            modeOwner = mode.Pointer;
            tally = new StandardScoreSnapshot(compiled.IfceRef0267, score.IfceRef0293, score.IfceRef0294,
                score.IfceRef0295, score.IfceRef0296, score.IfceRef0297, score.IfceRef0298, score.IfceRef0299, score.IfceRef0300, score.IfceRef0301);
            return true;
        }
    }
}
