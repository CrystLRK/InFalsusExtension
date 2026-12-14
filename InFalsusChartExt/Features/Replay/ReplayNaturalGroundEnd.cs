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
    // Observe the real _uz terminal transition in standard freeplay. The
    // finished tally must already be present before its final _Oz and remain
    // identical through aggregation and the terminal dispatch.
    internal static class ReplayNaturalGroundEnd
    {
        private const int GameScenePhaseOffset = 0x230;
        private const int PlayingPhase = 3;
        private const int EndingPhase = 4;
        private const byte Judging = 2;
        private const byte JudgeEnded = 1;

        internal readonly record struct Candidate(int Frame, IntPtr Score, IntPtr Mode, double FinishTimeMs,
            ReplayCompletionSample Completion);

        internal static bool TryArm(GameScene scene, Il2Cpp_E._VD judge, double chartTimeMs, out Candidate candidate, ReplayDiagnostics diag = null)
        {
            candidate = default;
            if (diag != null) { diag.Candidate = false; diag.CandidateFailure = "inactive-scene"; }
            if (scene == null || !scene.isActiveAndEnabled) return false;
            if (diag != null) diag.CandidateFailure = "judge-phase";
            if ((byte)Il2Cpp_E._VD._NEA != Judging) return false;
            if (diag != null) diag.CandidateFailure = "scene-phase";
            if (Marshal.ReadInt32(scene.Pointer, GameScenePhaseOffset) != PlayingPhase) return false;
            if (diag != null) diag.CandidateFailure = "tally-read";
            if (!TryRead(scene, judge, out var score, out var mode, out double finishTimeMs, out var tally))
                return false;

            diag?.Snapshot(finishTimeMs, tally);
            var completion = new ReplayCompletionSample(chartTimeMs, finishTimeMs, tally);
            if (!ReplayAutoRecording<ReplayConsumedInput>.IncludesEveryJudgment(completion))
            {
                if (diag != null) diag.CandidateFailure = chartTimeMs < finishTimeMs ? "early-clock" : "counts";
                return false;
            }
            if (diag != null) { diag.Candidate = true; diag.CandidateFailure = "ready"; }

            candidate = new Candidate(Time.frameCount, score, mode, finishTimeMs, completion);
            return true;
        }

        internal static bool TryConfirm(GameScene scene, Il2Cpp_E._VD judge, in Candidate candidate,
            ReplayDiagnostics diag = null)
        {
            string failure = candidate.Score == IntPtr.Zero ? "missing-candidate" :
                candidate.Frame != Time.frameCount ? "different-frame" :
                scene == null || !scene.isActiveAndEnabled ? "inactive-scene" :
                (byte)Il2Cpp_E._VD._NEA != JudgeEnded ? "not-ended" :
                Marshal.ReadInt32(scene.Pointer, GameScenePhaseOffset) != EndingPhase ? "scene-phase" :
                !TryRead(scene, judge, out var score, out var mode, out double finishTimeMs, out var tally) ? "tally-read" :
                score != candidate.Score || mode != candidate.Mode ? "owner" :
                finishTimeMs != candidate.FinishTimeMs ? "finish-time" :
                tally != candidate.Completion.Score ? "changed-tally" : null;
            if (diag != null) diag.ConfirmationFailure = failure ?? "ok";
            return failure == null;
        }

        private static bool TryRead(GameScene scene, Il2Cpp_E._VD judge, out IntPtr scoreOwner,
            out IntPtr modeOwner, out double finishTimeMs, out StandardScoreSnapshot tally)
        {
            scoreOwner = modeOwner = IntPtr.Zero;
            finishTimeMs = default;
            tally = default;
            var current = GameScene._xn;
            var player = LogicalNotePlayer._Qe;
            if (scene == null || current == null || current.Pointer != scene.Pointer || judge == null ||
                player == null || !player.isActiveAndEnabled || player.gameObject.Pointer != scene.gameObject.Pointer)
                return false;
            var mode = judge._wEA;
            if (mode == null || IL2CPP.il2cpp_object_get_class(mode.Pointer) !=
                    Il2CppClassPointerStore<Il2Cpp_E._xe>.NativeClassPtr || mode._a)
                return false;

            var score = judge._Lz();
            var compiled = player._ve;
            finishTimeMs = player._Xe;
            if (score == null || compiled == null || (byte)score._bCb != 3 || score._aCb ||
                !double.IsFinite(finishTimeMs) || finishTimeMs < 0 ||
                compiled._Dd <= 0 || score._cCb != compiled._Dd)
                return false;

            scoreOwner = score.Pointer;
            modeOwner = mode.Pointer;
            tally = new StandardScoreSnapshot(compiled._Dd, score._cCb, score._CCb,
                score._gCb, score._GCb, score._hCb, score._HCb, score._iCb, score._ICb, score._DCb);
            return true;
        }
    }
}
