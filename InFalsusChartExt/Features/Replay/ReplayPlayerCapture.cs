using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    // Register a source only if it can observe each native consumer phase and
    // the same tick's pre-force tally and actual terminal branch. The existing
    // owned Skynote consumer supplies its phase separately.
    internal interface IReplayPlayerSource
    {
        IDisposable Attach(GameScene scene, ReplayPlayerCapture capture);
    }

    internal sealed class ReplayPlayerCapture
    {
        private static IReplayPlayerSource _source;
        private static ReplayPlayerCapture _current;
        private static ReplayAutoRecording<ReplayConsumedInput> _writer;
        private static Task<string> _publication;
        private static int _publicationGeneration;
        internal readonly ReplayDiagnostics Diagnostics = ReplayDiagnostics.Active;

        internal bool Reject(string reason)
        {
            Diagnostics?.Fail(reason);
            return false;
        }

        private static void Admission(string reason)
        {
            if (ReplayDiagnostics.Active is { } run) run.Admission = reason;
        }
        private static (IntPtr Scene, IntPtr Compiled, int Generation) _officialExamined;

        private readonly GameScene _scene;
        private readonly ChartRuntimeFrame _frame;
        private readonly CustomLibraryGeneration _library;
        private readonly CustomChartPlan _chart;
        private readonly ReplayOfficialChart _official;
        private readonly bool _practice;
        private readonly IntPtr _player, _compiled;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private IntPtr _judge;
        private IDisposable _subscription;
        private IReplayPlayerAttempt<ReplayConsumedInput> _attempt;
        private ReplayVersionTwoGroundCapture _versionTwo;
        private ReplayPointerObservation _pointerObservation;
        private bool _allowVersionOne;
        private ulong _completionTick;
        private bool _canComplete;
        private bool _practiceSealed;
        private bool _practiceNeedsResume;
        private double _practicePublishDeadline;

        private ReplayPlayerCapture(GameScene scene, ChartRuntimeFrame frame, IntPtr player, IntPtr compiled,
            CustomLibraryGeneration library = null, CustomChartPlan chart = null, ReplayOfficialChart official = null,
            bool practice = false)
        {
            _scene = scene;
            _frame = frame;
            _library = library;
            _chart = chart;
            _official = official;
            _practice = practice;
            _player = player;
            _compiled = compiled;
        }

        internal ChartRuntimeFrame Frame => _frame;
        internal ReplayOfficialChart Official => _official;
        internal ValidatedCustomChartBlueprint Blueprint =>
            _library != null && _library.Library.TryGet(_chart.LogicalChartKey, out var chart) ? chart : null;
        internal static bool Available => _source != null;
        internal bool HasVersionTwo => _versionTwo != null;

        internal static void ObserveInstalledPracticeTarget(GameScene scene, CustomLibraryGeneration library,
            CustomChartPlan chart, bool practice)
        {
            ReplayNativeWatch.ForgetRetry();
            Admission("practice-target");
            if (_source == null) { Admission("no-source"); return; }
            try
            {
                Stop();
                if (ReplayRecordingPreference.Current?.Enabled != true) { Admission("disabled"); return; }
                if (AutoplayRuntime.Enabled) { Admission("auto"); return; }
                var frame = ChartRuntimeContext.Current;
                var player = LogicalNotePlayer.IfceRef0028;
                var compiled = player?.IfceRef0222;
                if (scene == null || scene.enabled == practice || GameScene.IfceRef0034?.Pointer != scene.Pointer ||
                    frame == null || !ChartRuntimeContext.IsActive || compiled == null ||
                    player.gameObject.Pointer != scene.gameObject.Pointer)
                    return;
                ReplayOfficialChart official = null;
                if (chart == null ? !ReplayOfficialChart.TryForRecording(GameScene.IfceRef0088, frame, out official) :
                    library == null || library.Retired || !ReferenceEquals(library, CustomSongRuntime.Generations.Active))
                    return;
                Arm(new ReplayPlayerCapture(scene, frame, player.Pointer, compiled.Pointer, library, chart, official, practice));
            }
            catch (Exception error)
            {
                Stop();
                ChartExtMod.Log.Warning("[Replay] Cannot observe practice attempt: " + error.Message);
            }
        }

        internal static void PausePractice(GameScene scene)
        {
            var capture = ForPractice(scene);
            if (capture == null || capture._attempt == null || capture._practiceSealed || capture._practiceNeedsResume)
                return;
            capture.Suspend();
            capture._practiceNeedsResume = true;
        }

        internal static void ResumePractice(GameScene scene, double chartMs)
        {
            var capture = ForPractice(scene);
            if (capture == null || !capture._practiceNeedsResume)
                return;
            capture._practiceNeedsResume = false;
            capture.ResumeAfterInputReset(chartMs);
        }

        internal static void SealPractice(GameScene scene, in ReplayCompletionSample sample)
        {
            var capture = ForPractice(scene);
            if (capture == null || capture._practiceSealed)
                return;
            capture.ObserveVerifiedCompletion(1, sample);
            if (!capture._canComplete)
                capture.Abort();
            else
                capture._practiceSealed = true;
        }

        internal static void CommitPractice(GameScene scene)
        {
            var capture = ForPractice(scene);
            if (capture?._practiceSealed != true || capture._practicePublishDeadline != 0)
                return;
            capture._practicePublishDeadline = Time.realtimeSinceStartupAsDouble + 20d;
            capture.PublishPracticeIfReady();
        }

        internal static void DiscardPractice(GameScene scene)
        {
            var capture = ForPractice(scene);
            if (capture != null && capture._practicePublishDeadline == 0)
                capture.Abort();
        }

        private static ReplayPlayerCapture ForPractice(GameScene scene) =>
            _current?._practice == true && scene != null && _current._scene?.Pointer == scene.Pointer ? _current : null;

        internal static void BindSource(IReplayPlayerSource source)
        {
            ArgumentNullException.ThrowIfNull(source);
            if (ReferenceEquals(_source, source))
                return;
            Stop();
            _source = source;
        }

        internal static void UnbindSource(IReplayPlayerSource source)
        {
            if (!ReferenceEquals(_source, source))
                return;
            _source = null;
            Stop();
        }

        internal static void OnCustomChartInstalled(GameScene target, CustomChartLaunchRequest request)
        {
            ReplayNativeWatch.ForgetRetry();
            Admission("custom-target");
            if (_source == null) { Admission("no-source"); return; }

            try
            {
                Stop();
                if (ReplayRecordingPreference.Current?.Enabled != true) { Admission("disabled"); return; }
                if (AutoplayRuntime.Enabled) { Admission("auto"); return; }
                var payload = GameScene.IfceRef0088;
                var frame = ChartRuntimeContext.Current;
                var library = CustomSongRuntime.Generations.Active;
                var player = LogicalNotePlayer.IfceRef0028;
                var compiled = player?.IfceRef0222;
                if (target == null || request.Phase != CustomChartLaunchPhase.Installed ||
                    !OwnedCustomSceneFlow.Matches(request, payload)) { Admission("custom-payload"); return; }
                if ((byte)payload.IfceRef0117 != 3 || (byte)payload.IfceRef0118 != 0 ||
                    payload.IfceRef0073.underlyingValue != 0 || payload.IfceRef0116.Value != 0) { Admission("custom-mode"); return; }
                if (frame == null || !ChartRuntimeContext.IsActive) { Admission("custom-frame"); return; }
                if (library == null || library.Retired || library.Number != request.LibraryGeneration)
                    { Admission("custom-generation"); return; }
                if (compiled == null || player.gameObject.Pointer != target.gameObject.Pointer)
                    { Admission("custom-player"); return; }

                Arm(new ReplayPlayerCapture(target, frame, player.Pointer, compiled.Pointer, library, request.Chart));
            }
            catch (Exception error)
            {
                Stop();
                ChartExtMod.Log.Warning("[Replay] Cannot observe player attempt: " + error.Message);
            }
        }

        private static void Arm(ReplayPlayerCapture capture)
        {
            _current = capture;
            var diag = capture.Diagnostics;
            diag?.Identify(capture._practice ? "practice" : capture._official != null ? "official" : "custom",
                capture._scene.Pointer, capture._compiled);
            var subscription = _source.Attach(capture._scene, capture);
            if (!ReferenceEquals(_current, capture) || subscription == null)
            {
                capture.Reject(subscription == null ? "source-subscription" : "source-replaced");
                subscription?.Dispose();
                capture.Abort();
                return;
            }
            capture._subscription = subscription;
            if (diag != null)
            {
                diag.Admission = "subscribed";
                diag.Stage = "waiting-judge";
                diag.PointerReady = capture._practice;
            }
            if (capture._practice)
                return;
            try
            {
                capture._pointerObservation = ReplayPointerObservation.TryAttach(capture._scene);
                if (diag != null) diag.PointerReady = capture._pointerObservation != null;
            }
            catch (Exception error)
            {
                Admission("pointer-exception");
                ChartExtMod.Log.Warning("[Replay] Cannot observe pointer: " + error.Message);
            }
        }

        private static void TryArmOfficial()
        {
            var scene = GameScene.IfceRef0034;
            if (scene == null)
            {
                _officialExamined = default;
                return;
            }
            if (_source == null) { Admission("no-source"); return; }
            if (_current != null || !scene.isActiveAndEnabled) return;
            var pending = ReplayDiagnostics.Active;
            if (ReplayNativeWatch.BlocksHotReload || ReplayRecordingPreference.Current?.Enabled != true ||
                AutoplayRuntime.Enabled || AutoplayScoreGuard.UsedAutoplayThisChart)
            {
                if (pending?.Stage == "installed" && pending.Admission == "not-examined")
                {
                    pending.Admission = ReplayNativeWatch.BlocksHotReload ? "watch" :
                        ReplayRecordingPreference.Current?.Enabled != true ? "disabled" : "auto";
                    pending.Route = pending.Admission;
                }
                return;
            }

            var payload = GameScene.IfceRef0088;
            var frame = ChartRuntimeContext.Current;
            var player = LogicalNotePlayer.IfceRef0028;
            var compiled = player?.IfceRef0222;
            string unavailable = payload == null ? "payload" :
                frame == null || !ChartRuntimeContext.IsActive ? "frame" : player == null ? "player" :
                compiled == null || compiled.IfceRef0267 <= 0 ? "compiled" : GameScene.IfceRef0224 == null ? "judge" :
                player.gameObject.Pointer != scene.gameObject.Pointer ? "player-owner" :
                CustomSongRuntime.TryGetSongByRuntimeId(payload.IfceRef0070.Id.Value, out _) ? "custom" : null;
            if (unavailable != null)
            {
                if (pending?.Stage == "installed" && pending.Route == "not-armed" &&
                    (pending.Admission == "not-examined" || pending.Admission == "waiting-official"))
                {
                    pending.Admission = "waiting-official";
                    pending.Rejection = unavailable;
                }
                return;
            }
            var owner = (scene.Pointer, compiled.Pointer, frame.Generation);
            if (_officialExamined == owner || TimingGroupRuntime.IsPauseLayerActive())
                return;
            _officialExamined = owner;
            ReplayNativeWatch.ForgetRetry();
            pending?.Identify("official", scene.Pointer, compiled.Pointer);
            if (ReplayOfficialChart.TryForRecording(payload, frame, out var chart))
                Arm(new ReplayPlayerCapture(scene, frame, player.Pointer, compiled.Pointer, official: chart));
            else Admission("official-chart");
        }

        internal static bool TryGetNativeInputReceiptSink(IntPtr judge, out ReplayPlayerCapture capture,
            out IReplayNativeInputReceiptSink sink)
        {
            capture = _current;
            sink = null;
            if (capture?._subscription is not IReplayNativeInputReceiptSink observer) return false;
            string skip = capture._practiceSealed || capture._practiceNeedsResume ? "practice-paused" :
                judge == IntPtr.Zero || (capture._judge != IntPtr.Zero && capture._judge != judge) ? "judge" :
                capture._ownerThread != Environment.CurrentManagedThreadId ? "thread" :
                !capture.OwnsSession() ? "owner" : (byte)IfceRef0010.IfceRef0026.IfceRef0001 != 2 ? "phase" :
                TimingGroupRuntime.IsPauseLayerActive() ? "pause" : null;
            if (skip != null)
            {
                if (capture.Diagnostics is { } diag) { ++diag.RejectedSamples; diag.Rejection = skip; }
                return false;
            }

            sink = observer;
            return true;
        }

        // The source calls this once immediately before the first accepted
        // gameplay phase, after native input initialization and access checks.
        internal bool TryBegin(string extensionRulesSha256, ReadOnlySpan<byte> gameplayParameters, bool allowVersionOne)
        {
            if (!OwnsSession()) return Reject("begin-owner");
            if (_attempt != null) return Reject("duplicate-attempt");
            if (_publication is { IsCompleted: false }) return Reject("publication-busy");
            var judge = GameScene.IfceRef0224;
            var mode = judge.IfceRef0271;
            var score = judge.IfceRef0270();
            var profile = BuildProfile.Current;
            if (!profile.CoreAbiValidated || (byte)IfceRef0010.IfceRef0026.IfceRef0001 != 2 ||
                TimingGroupRuntime.IsPauseLayerActive() || mode == null ||
#if LAYER_CANVAS
                IL2CPP.il2cpp_object_get_class(mode.Pointer) != Il2CppClassPointerStore<IfceRef0010.IfceRef0408>.NativeClassPtr ||
#else
                IL2CPP.il2cpp_object_get_class(mode.Pointer) != Il2CppClassPointerStore<IfceRef0010.IfceRef0226>.NativeClassPtr ||
#endif
                score == null || (byte)score.IfceRef0277 != 3 || score.IfceRef0276)
            {
                Reject("begin-mode-or-score");
                Abort();
                return false;
            }
            var identity = _official?.Target.Version ?? default;
            if (_official == null && !ReplayVersions.TryForCustom(_library, _chart, profile.GameAssemblyHash,
                profile.MetadataHash, extensionRulesSha256, out identity))
            {
                Reject("custom-version");
                Abort();
                return false;
            }

            _judge = judge.Pointer;
            _writer ??= new ReplayAutoRecording<ReplayConsumedInput>(ReplayLibrary.DirectoryPath, ReplayConsumedInputCodec.Instance);
            _attempt = _writer.BeginPlayerAttempt(true, identity, gameplayParameters);
            if (_attempt == null || (allowVersionOne && _frame.Skynotes?.NativeIds.Count > 0 &&
                !SkynoteRuntime.TryAttachReplayCapture(_frame, judge, _writer, _attempt)))
            {
                Reject("writer-or-skynote");
                Abort();
                return false;
            }
            if ((_pointerObservation != null || _practice) && double.IsFinite(judge.IfceRef0334) && judge.IfceRef0334 > 0)
            {
                var target = _official?.Target ?? new ReplayTarget(ReplaySongSource.Custom, _chart.Song.Config.Id,
                    (byte)_chart.Slot, ReplayVersions.WithJudgmentVersion(identity.ChartSha256,
                        profile.GameAssemblyHash, profile.MetadataHash, ReplayVersions.VersionTwoRulesSha256));
                _versionTwo = new ReplayVersionTwoGroundCapture(target, gameplayParameters, judge.IfceRef0334, Diagnostics);
            }
            _allowVersionOne = allowVersionOne;
            if (!allowVersionOne && _versionTwo == null)
                return Reject(_pointerObservation == null && !_practice ? "no-pointer" : "sensitivity");
            if (Diagnostics != null)
            {
                Diagnostics.Began = true;
                Diagnostics.Stage = _versionTwo == null ? "capture-v1" : "capture-v2";
            }
            return true;
        }

        internal void ObserveVersionTwo(in ReplayNativeInputReceipt receipt)
        {
            if (_versionTwo != null && !_versionTwo.Observe(receipt))
            {
                Reject("v2-evaluation");
                _versionTwo = null;
            }
        }

        internal static void ObserveSkynoteAction(IfceRef0010.IfceRef0026 judge, double chartTimeMs)
        {
            var capture = _current;
            if (capture?._versionTwo != null && judge != null && capture._judge == judge.Pointer &&
                capture._ownerThread == Environment.CurrentManagedThreadId &&
                !capture._versionTwo.ObserveSkynoteAction(chartTimeMs))
            {
                capture.Reject("skynote-phase");
                capture._versionTwo = null;
            }
        }

        internal static void ObservePointer(ReplayPointerInputReceiver receiver, float displacement, double seconds)
        {
            var capture = _current;
            if (capture?._pointerObservation?.Matches(receiver) == true)
                capture.ObservePointer(displacement, seconds);
        }

        internal static void ObservePracticePointer(GameScene scene, float displacement, double seconds)
        {
            ForPractice(scene)?.ObservePointer(displacement, seconds);
        }

        private void ObservePointer(float displacement, double seconds)
        {
            if (_versionTwo == null || _practiceSealed || _practiceNeedsResume)
                return;

            try
            {
                if (_ownerThread != Environment.CurrentManagedThreadId || !OwnsSession() ||
                    (byte)IfceRef0010.IfceRef0026.IfceRef0001 != 2 || TimingGroupRuntime.IsPauseLayerActive())
                    return;
                var judge = GameScene.IfceRef0224;
                float raw = BitConverter.Int32BitsToSingle(
                    Marshal.ReadInt32(judge.Pointer, NativeLayoutCatalog.SkyJudge.CursorRaw));
                float limited = BitConverter.Int32BitsToSingle(
                    Marshal.ReadInt32(judge.Pointer, NativeLayoutCatalog.SkyJudge.CursorX));
                if (!_versionTwo.ObservePointer(displacement, seconds, judge.IfceRef0334, raw, limited))
                    _versionTwo = null;
            }
            catch (Exception error)
            {
                Reject("pointer-exception");
                _versionTwo = null;
                ChartExtMod.Log.Warning("[Replay] Pointer observation closed: " + error.Message);
            }
        }

        internal bool Consumed(double chartTimeMs, ReplayInputPhase phase, ReplayConsumedInput input)
        {
            _canComplete = false;
            if (OwnsSession() && _attempt != null && phase != ReplayInputPhase.Skynote &&
                _attempt.TryRecordConsumed(chartTimeMs, phase, input))
                return true;
            Reject("consumed-input");
            Abort();
            return false;
        }

        internal void Suspend()
        {
            _canComplete = false;
            if (OwnsSession())
                _attempt?.Suspend();
        }

        internal bool ResumeAfterInputReset(double chartTimeMs)
        {
            if (OwnsSession() && _attempt?.TryResumeAfterInputReset(chartTimeMs) == true)
            {
                _versionTwo?.Resume();
                return true;
            }
            Reject("resume-input-reset");
            Abort();
            return false;
        }

        internal void ObserveVerifiedCompletion(ulong tick, in ReplayCompletionSample sample)
        {
            _completionTick = tick;
            _canComplete = tick != 0 && OwnsSession() && _writer?.ObserveCompletionCandidate(_attempt, sample) == true;
        }

        internal void End(ulong tick, ReplayRunEnd end)
        {
            if (!ReferenceEquals(_current, this))
                return;
            bool owns = OwnsSession();
            if (owns && _canComplete && tick == _completionTick && end == ReplayRunEnd.Natural)
            {
                DateTime completedUtc = DateTime.UtcNow;
                if (!TryPublishVersionTwo(completedUtc) && _allowVersionOne)
                {
                    string songId = _official?.Target.SongId ?? _chart.Song.Config.Id;
                    if (_writer.TryFinish(_attempt, end, songId, completedUtc, out Task<string> publication))
                    {
                        _publicationGeneration = _frame.Generation;
                        _publication = publication;
                        if (Diagnostics != null) { Diagnostics.Stage = "queued-v1"; Diagnostics.Saved = true; }
                    }
                }
            }
            else Reject(!owns ? "end-owner" : !_canComplete ? "end-candidate" :
                tick != _completionTick ? "end-tick" : "not-natural");
            Abort();
        }

        private bool TryPublishVersionTwo(DateTime completedUtc)
        {
            if (_versionTwo == null) return Reject("no-v2");
            if (_scene.IfceRef0272 is not { } owner || owner.Pointer == IntPtr.Zero) return Reject("missing-result-owner");
            if (ResultsScene.IfceRef0332?.Pointer != owner.Pointer) return Reject("result-owner-mismatch");

            GameResultV4 result = ResultsScene.IfceRef0047;
            if (result.SongId.Value != (_official?.RuntimeSongId ?? _chart.Song.RuntimeSongId) ||
                result.Difficulty != (_official?.Difficulty ?? _chart.Difficulty))
                return Reject("result-chart-mismatch");
            var recorded = _versionTwo.Finish(new ReplayResultSummary(result.PlayerScore, result.MaxCombo,
                (byte)result.Lamp, (byte)result.CalculatedResultClear, result.CalculatedPaceValue,
                ReadJudgments(result.TapCounts), ReadJudgments(result.HoldCounts),
                ReadJudgments(result.SkyAreaCounts), ReadJudgments(result.FlickCounts)));
            if (recorded == null)
                return Reject("invalid-result-or-events");

            ReplayNativeWatch.Remember(recorded, owner.Pointer, result);
            _publicationGeneration = _frame.Generation;
            string directory = ReplayLibrary.DirectoryPath;
            _publication = Task.Run(() => ReplayFile.PublishAutomatic(directory, recorded.Target.SongId, completedUtc,
                path => ReplayFile.WriteVersionTwo(path, recorded)));
            if (Diagnostics != null) { Diagnostics.Stage = "remembered-queued-v2"; Diagnostics.Saved = true; }
            return true;
        }

        private static ReplayJudgments ReadJudgments(JudgementTypeCount counts) => new(
            counts.None, counts.Miss, counts.NearEarly, counts.NearLate,
            counts.PerfectEarly, counts.PerfectLate, counts.Shiny);

        internal void Abort()
        {
            if (ReferenceEquals(_current, this))
                Stop();
        }

        private bool OwnsSession()
        {
            if (!ReferenceEquals(_current, this) || !StillInstalled() ||
                ReplayRecordingPreference.Current?.Enabled != true ||
                AutoplayRuntime.Enabled || AutoplayScoreGuard.UsedAutoplayThisChart)
                return false;
            var scene = GameScene.IfceRef0034;
            var judge = GameScene.IfceRef0224;
            var player = LogicalNotePlayer.IfceRef0028;
            return scene != null && scene.Pointer == _scene.Pointer &&
                judge != null && (_judge == IntPtr.Zero || judge.Pointer == _judge) && player != null &&
                player.Pointer == _player && player.IfceRef0222?.Pointer == _compiled;
        }

        private bool StillInstalled() =>
            _scene != null && _scene.gameObject.scene.isLoaded &&
            ChartRuntimeContext.IsActive && ReferenceEquals(ChartRuntimeContext.Current, _frame) &&
            (_official != null ? _official.Matches(GameScene.IfceRef0088) : !_library.Retired);

        internal static void ObserveFrameEnd()
        {
            var capture = _current;
            if (capture?._subscription is not IReplayNativeInputReceiptSink observer)
                return;
            try
            {
                if (capture._practice)
                {
                    capture.PublishPracticeIfReady();
                    return;
                }
                if (capture._ownerThread == Environment.CurrentManagedThreadId && capture.OwnsSession())
                    observer.ObserveFrameEnd();
                else
                {
                    capture.Reject("frame-owner");
                    capture.Abort();
                }
            }
            catch (Exception error)
            {
                capture.Reject("frame-exception");
                capture.Abort();
                ChartExtMod.Log.Warning("[Replay] Player capture closed: " + error.Message);
            }
        }

        private void PublishPracticeIfReady()
        {
            if (_practicePublishDeadline == 0)
                return;
            if (!OwnsSession() || Time.realtimeSinceStartupAsDouble >= _practicePublishDeadline)
            {
                Abort();
                return;
            }
            if (ResultsScene.IfceRef0332?.Pointer != _scene.IfceRef0272?.Pointer || _scene.IfceRef0272 == null)
                return;
            End(_completionTick, ReplayRunEnd.Natural);
        }

        internal static void Tick()
        {
            if (_current != null)
            {
                string reason = !_current.StillInstalled() ? "uninstalled" :
                    ReplayRecordingPreference.Current?.Enabled != true ? "disabled" :
                    AutoplayRuntime.Enabled || AutoplayScoreGuard.UsedAutoplayThisChart ? "auto" : null;
                if (reason != null) { _current.Reject(reason); Stop(); }
            }

            if (_publication is { IsCompleted: true })
            {
                var publication = _publication;
                _publication = null;
                ReplayDiagnostics.Message($"g={_publicationGeneration} publication={publication.Status}");
                if (publication.IsFaulted)
                    ChartExtMod.Log.Warning("[Replay] " + publication.Exception.GetBaseException().Message);
            }
            try { TryArmOfficial(); }
            catch (Exception error)
            {
                Stop();
                ChartExtMod.Log.Warning("[Replay] Cannot observe official attempt: " + error.Message);
            }
        }

        internal static void Stop()
        {
            var capture = _current;
            _current = null;
            if (capture == null)
                return;
            capture.Reject("stopped");
            _writer?.AbortAttempt(capture._attempt);
            try { capture._pointerObservation?.Dispose(); }
            catch (Exception error) { ChartExtMod.Log.Warning("[Replay] " + error.Message); }
            try { capture._subscription?.Dispose(); }
            catch (Exception error) { ChartExtMod.Log.Warning("[Replay] " + error.Message); }
            finally { capture._subscription = null; }
        }
    }
}
