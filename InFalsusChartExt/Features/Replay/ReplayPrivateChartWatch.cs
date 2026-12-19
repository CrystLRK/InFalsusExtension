using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace InFalsusChartExt
{
    internal sealed class ReplayPrivateChartWatch : IReplayWatchLauncher
    {
        internal static readonly ReplayPrivateChartWatch Instance = new();

        // Native six-lane input snapshots at each ground evaluation, full range and 1x.
        internal static ReadOnlySpan<byte> GroundParameters => "IFCE native ground evaluation v1"u8;

        private ReplayPrivateChartWatch() { }

        public bool TryPrepare(out ReplayWatchTarget target, out string error)
        {
            target = null;
            if (!ReplayLibraryOverlay.CanOpen ||
                !PracticeCustomSelection.TryCapture(PracticeSelectionLease.CurrentSelection(), out var selection))
            {
                error = "请先在选曲页选定对应的自制谱及难度。";
                return false;
            }

            var profile = BuildProfile.Current;
            if (!profile.CoreAbiValidated ||
                !selection.TryGetReplayVersion(profile.GameAssemblyHash, profile.MetadataHash,
                    ReplayVersions.LocalRulesSha256, out var identity))
            {
                error = "当前选谱的冻结版本或游戏判定版本不可用。";
                return false;
            }

            target = new ReplayWatchTarget(identity, GroundParameters, selection, GroundInputError);
            error = null;
            return true;
        }

        public bool TryStart(ReplayWatchTarget target, ReplayPlayback<ReplayConsumedInput> playback, out string error)
        {
#if LAYER_CANVAS
            if (!ReplayNativeWatch.CanWatch(out error)) return false;
#endif
            if (!ReplayLibraryOverlay.CanOpen || target?.Selection is not PracticeCustomSelection selection)
            {
                error = "选曲页已关闭，请重新选择谱面。";
                return false;
            }

            string visitError = null;
            bool opened = PracticeRuntime.TryOpenSelectedChart(selection, (lease, run, system) =>
                ReplayWatchVisit.Create(lease, run, system, playback, out visitError), out error);
            if (!opened && visitError != null)
                error = visitError;
            return opened;
        }

        private static string GroundInputError(ReplayPlayback<ReplayConsumedInput> playback)
        {
            uint initialized = 0, pending = 0;
            double pendingTime = 0, lastEvaluation = double.NegativeInfinity;
            foreach (ref readonly var row in playback.UnreadEntries)
            {
                if (row.ChartTimeMs < lastEvaluation || (pending != 0 && row.ChartTimeMs != pendingTime))
                    return "回放的地面相位时刻不连续。";
                switch (row.Phase)
                {
                    case ReplayInputPhase.GroundContact:
                        uint lane = 1u << row.Input.Control;
                        if ((pending & lane) != 0)
                            return "同一地面相位包含重复键槽。";
                        pending |= lane;
                        initialized |= lane;
                        pendingTime = row.ChartTimeMs;
                        break;
                    case ReplayInputPhase.GroundEvaluation:
                        if (initialized != ReplayConsumedInput.GroundLaneMask)
                            return "回放缺少地面输入初始值。";
                        pending = 0;
                        lastEvaluation = row.ChartTimeMs;
                        break;
                    default:
                        return "当前独立宿主仅支持连续的地面 Tap/Hold 回放。";
                }
            }

            return double.IsFinite(lastEvaluation) && pending == 0 ? null : "回放缺少完整的地面判定相位。";
        }
    }

    internal sealed class ReplayWatchVisit : IIndependentChartVisit, IReplayPlaybackHost
    {
        private const int RowsPerTick = 512;

        private readonly PracticeSelectionLease _lease;
        private readonly PracticeChartRun _run;
        private readonly PracticeGroundInput _ground;
        private readonly PracticeField _field;
        private readonly List<PracticeGroundInput.GroundResult> _results = new();
        private ReplayPlaybackRun _playback;
        private readonly double[] _contactClock = new double[ReplayConsumedInput.GroundLaneCount];
        private uint _held;
        private double _time, _horizon;
        private bool _paused, _catchingUp, _audioFinished, _finished;
        private string _error;

        private ReplayWatchVisit(PracticeSelectionLease lease, PracticeChartRun run,
            PracticeGroundInput ground, PracticeField field)
        {
            _lease = lease;
            _run = run;
            _ground = ground;
            _field = field;
            _time = run.StartMs;
        }

        public object ActiveAttempt => _run.Session.Active;

        internal static IIndependentChartVisit Create(PracticeSelectionLease lease, PracticeChartRun run,
            IntPtr system, ReplayPlayback<ReplayConsumedInput> playback, out string error)
        {
            var entries = playback.UnreadEntries;
            if (entries.IsEmpty || !run.Session.TryExtendUnstartedRange(entries[0].ChartTimeMs, entries[^1].ChartTimeMs))
            {
                error = "回放的判定时钟超出当前独立谱面范围。";
                return null;
            }

            var selection = new PracticeSelection(run.StartMs, run.EndMs, run.StartMs, 1);
            if (!run.Session.TryRequestRestart(selection, out var restart))
            {
                error = "无法准备独立回放区间。";
                return null;
            }

            PracticeGroundInput ground = null;
            PracticeField field = null;
            if (!run.TryCommitPrepared(restart, system, 0, chart =>
            {
                RequireGroundChart(chart);
                ground = new PracticeGroundInput(chart, selection);
                field = new PracticeField(chart, selection);
            }, out error))
                return null;

            var visit = new ReplayWatchVisit(lease, run, ground, field);
            if (!ReplayPlaybackRun.TryAttach(playback, visit, restart, out visit._playback))
            {
                error = "无法接管当前回放输入。";
                return null;
            }
            return visit;
        }

        private static void RequireGroundChart(PracticeAttemptChart chart)
        {
            for (int i = 0; i < chart.NativeNoteCount; i++)
            {
                if (!chart.TryDescribeNative(i, out var note) || note.Side is < 1 or > 3 ||
                    (note.Kind == VisualNoteKind.Tap ? !chart.TryGetTap(i, out _) :
                        note.Kind != VisualNoteKind.Hold || !chart.TryGetGroundHold(i, out _, out _)))
                    throw new InvalidDataException("当前独立宿主尚不能消费本谱的全部音符。");
            }
        }

        public bool Tick()
        {
            if (!_lease.IsCurrent)
                return false;
            _lease.MaintainPreviewPause();
            if (_paused || _finished)
                return true;

            if (!_catchingUp && !_audioFinished)
            {
                if (!_run.Session.TryTickPlayback(out _horizon, out _audioFinished))
                    return true;
            }

            switch (_playback.Pump(_horizon, RowsPerTick))
            {
                case ReplayPumpStatus.BatchLimit:
                    if (!_catchingUp && !_audioFinished)
                        _catchingUp = _run.Session.TrySuspendPlayback();
                    return true;
                case ReplayPumpStatus.WaitingForChartClock:
                    if (_audioFinished)
                    {
                        Fail("回放结束时仍有未到时的判定输入。");
                        return true;
                    }
                    break;
                case ReplayPumpStatus.InputEnded:
                    _finished = _audioFinished;
                    break;
                default:
                    Fail("独立玩法未能消费此回放的输入。");
                    return true;
            }

            _time = Math.Max(_time, _horizon);
            if (_catchingUp)
            {
                _catchingUp = false;
                Resume();
            }
            return true;
        }

        public bool TryConsume(object attempt, in ReplayInputEntry<ReplayConsumedInput> entry)
        {
            if (!ReferenceEquals(attempt, ActiveAttempt))
                return false;

            switch (entry.Phase)
            {
                case ReplayInputPhase.GroundContact:
                    _contactClock[entry.Input.Control] = entry.Input.InputTimeSeconds;
                    return true;
                case ReplayInputPhase.GroundEvaluation:
                    uint bits = (uint)entry.Input.Control;
                    uint mask = ReplayConsumedInput.GroundLaneMask;
                    uint pressed = bits & mask;
                    uint held = (bits >> ReplayConsumedInput.GroundLaneCount) & mask;
                    uint alreadyConsumed = (bits >> (2 * ReplayConsumedInput.GroundLaneCount)) & mask;
                    Span<double> releasedAt = stackalloc double[ReplayConsumedInput.GroundLaneCount];
                    for (int lane = 0; lane < releasedAt.Length; lane++)
                        releasedAt[lane] = entry.ChartTimeMs -
                            (entry.Input.InputTimeSeconds - _contactClock[lane]) * 1000.0;

                    _results.Clear();
                    if (!_ground.TryAdvance(entry.ChartTimeMs, pressed & ~alreadyConsumed, held, 0,
                            _results, releasedAt))
                        return false;
                    foreach (var result in _results)
                        if (result.RetireVisual)
                            _field.Settle(result.Id);
                    _held = held;
                    _time = entry.ChartTimeMs;
                    return true;
                default:
                    return false;
            }
        }

        public bool TryReanchorInput(object attempt, double chartTimeMs) => false;

        public void OnFocusLost()
        {
            if (!_paused && !_finished)
                Pause();
        }

        private void Pause()
        {
            if (_catchingUp || _run.Session.TrySuspendPlayback())
                _paused = true;
            else
                Fail("无法暂停独立回放，已关闭播放。");
        }

        private void Resume()
        {
            if (_catchingUp || _run.Session.TryResumePlayback(out _error))
            {
                _paused = false;
                _error = null;
            }
            else
                _paused = true;
        }

        private void Fail(string error)
        {
            _finished = true;
            _error = error;
            _playback.Dispose();
            _run.Dispose();
        }

        public bool Draw()
        {
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            float width = Mathf.Min(screen.width * .88f, screen.height * .95f);
            var field = new Rect((screen.width - width) * .5f, 68f, width, Mathf.Max(1f, screen.height - 150f));
            if (Event.current.type == EventType.Repaint)
            {
                PracticeField.DrawRect(screen, new Color(.018f, .030f, .049f));
                _field.Draw(field, _time, _held, _ground);
            }
            GUI.Label(new Rect(22f, 18f, 220f, 30f), "独立回放");
            if (GUI.Button(new Rect(screen.width - 128f, 16f, 106f, 34f), "退出回放"))
                return false;

            if (!_finished && GUI.Button(new Rect(field.x, screen.height - 58f, 96f, 32f),
                _paused ? "继续" : "暂停"))
            {
                if (_paused)
                    Resume();
                else
                    Pause();
            }
            string message = _error ?? (_finished ? "回放结束" : null);
            if (message != null)
                GUI.Label(new Rect(field.x + 111f, screen.height - 58f, Mathf.Max(1f, field.width - 111f), 38f),
                    message);
            return true;
        }

        public void Dispose()
        {
            _playback.Dispose();
            try { _run.Dispose(); }
            finally { _lease.Dispose(); }
        }
    }
}
