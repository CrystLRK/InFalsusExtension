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
            if (_source == null)
                return;
            try
            {
                Stop();
                if (ReplayRecordingPreference.Current?.Enabled != true || AutoplayRuntime.Enabled)
                    return;
                var frame = ChartRuntimeContext.Current;
                var player = LogicalNotePlayer._Qe;
                var compiled = player?._ve;
                if (scene == null || scene.enabled == practice || GameScene._xn?.Pointer != scene.Pointer ||
                    frame == null || !ChartRuntimeContext.IsActive || compiled == null ||
                    player.gameObject.Pointer != scene.gameObject.Pointer)
                    return;
                ReplayOfficialChart official = null;
                if (chart == null ? !ReplayOfficialChart.TryForRecording(GameScene._dN, frame, out official) :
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
            capture.ObserveBeforeForcedCount(1, sample);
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
            if (_source == null)
                return;

            try
            {
                Stop();
                if (ReplayRecordingPreference.Current?.Enabled != true || AutoplayRuntime.Enabled)
                    return;
                var payload = GameScene._dN;
                var frame = ChartRuntimeContext.Current;
                var library = CustomSongRuntime.Generations.Active;
                var player = LogicalNotePlayer._Qe;
                var compiled = player?._ve;
                if (target == null || request.Phase != CustomChartLaunchPhase.Installed ||
                    !OwnedCustomSceneFlow.Matches(request, payload) ||
                    (byte)payload._iYA != 3 || (byte)payload._IYA != 0 ||
                    payload._GYA.underlyingValue != 0 || payload._HYA.Value != 0 ||
                    frame == null || !ChartRuntimeContext.IsActive ||
                    library == null || library.Retired || library.Number != request.LibraryGeneration ||
                    compiled == null || player.gameObject.Pointer != target.gameObject.Pointer)
                    return;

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
            var subscription = _source.Attach(capture._scene, capture);
            if (!ReferenceEquals(_current, capture) || subscription == null)
            {
                subscription?.Dispose();
                capture.Abort();
                return;
            }
            capture._subscription = subscription;
            if (capture._practice)
                return;
            try { capture._pointerObservation = ReplayPointerObservation.TryAttach(capture._scene); }
            catch (Exception error)
            {
                ChartExtMod.Log.Warning("[Replay] Cannot observe pointer: " + error.Message);
            }
        }

        private static void TryArmOfficial()
        {
            var scene = GameScene._xn;
            if (scene == null)
            {
                _officialExamined = default;
                return;
            }
            if (_source == null || _current != null || !scene.isActiveAndEnabled ||
                ReplayNativeWatch.BlocksHotReload || ReplayRecordingPreference.Current?.Enabled != true ||
                AutoplayRuntime.Enabled || AutoplayScoreGuard.UsedAutoplayThisChart)
                return;

            var payload = GameScene._dN;
            var frame = ChartRuntimeContext.Current;
            var player = LogicalNotePlayer._Qe;
            var compiled = player?._ve;
            if (payload == null || frame == null || !ChartRuntimeContext.IsActive || player == null ||
                compiled == null || compiled._Dd <= 0 || GameScene._DN == null ||
                player.gameObject.Pointer != scene.gameObject.Pointer ||
                CustomSongRuntime.TryGetSongByRuntimeId(payload._LYA.Id.Value, out _))
                return;
            var owner = (scene.Pointer, compiled.Pointer, frame.Generation);
            if (_officialExamined == owner || TimingGroupRuntime.IsPauseLayerActive())
                return;
            _officialExamined = owner;
            ReplayNativeWatch.ForgetRetry();
            if (ReplayOfficialChart.TryForRecording(payload, frame, out var chart))
                Arm(new ReplayPlayerCapture(scene, frame, player.Pointer, compiled.Pointer, official: chart));
        }

        internal static bool TryGetNativeInputReceiptSink(IntPtr judge, out ReplayPlayerCapture capture,
            out IReplayNativeInputReceiptSink sink)
        {
            capture = _current;
            sink = null;
            if (capture?._subscription is not IReplayNativeInputReceiptSink observer ||
                capture._practiceSealed || capture._practiceNeedsResume ||
                judge == IntPtr.Zero || (capture._judge != IntPtr.Zero && capture._judge != judge) ||
                capture._ownerThread != Environment.CurrentManagedThreadId || !capture.OwnsSession() ||
                (byte)Il2Cpp_E._VD._a != 2 || TimingGroupRuntime.IsPauseLayerActive())
                return false;

            sink = observer;
            return true;
        }

        // The source calls this once immediately before the first accepted
        // gameplay phase, after native input initialization and access checks.
        internal bool TryBegin(string extensionRulesSha256, ReadOnlySpan<byte> gameplayParameters, bool allowVersionOne)
        {
            if (!OwnsSession() || _attempt != null || _publication is { IsCompleted: false })
                return false;
            var judge = GameScene._DN;
            var mode = judge._wEA;
            var score = judge._Lz();
            var profile = BuildProfile.Current;
            if (!profile.CoreAbiValidated || (byte)Il2Cpp_E._VD._a != 2 ||
                TimingGroupRuntime.IsPauseLayerActive() || mode == null ||
                IL2CPP.il2cpp_object_get_class(mode.Pointer) != Il2CppClassPointerStore<Il2Cpp_E._xe>.NativeClassPtr ||
                score == null || (byte)score._bCb != 3 || score._aCb)
            {
                Abort();
                return false;
            }
            var identity = _official?.Target.Version ?? default;
            if (_official == null && !ReplayVersions.TryForCustom(_library, _chart, profile.GameAssemblyHash,
                profile.MetadataHash, extensionRulesSha256, out identity))
            {
                Abort();
                return false;
            }

            _judge = judge.Pointer;
            _writer ??= new ReplayAutoRecording<ReplayConsumedInput>(ReplayLibrary.DirectoryPath, ReplayConsumedInputCodec.Instance);
            _attempt = _writer.BeginPlayerAttempt(true, identity, gameplayParameters);
            if (_attempt == null || (allowVersionOne && _frame.Skynotes?.NativeIds.Count > 0 &&
                !SkynoteRuntime.TryAttachReplayCapture(_frame, judge, _writer, _attempt)))
            {
                Abort();
                return false;
            }
            if ((_pointerObservation != null || _practice) && double.IsFinite(judge._vEA) && judge._vEA > 0)
            {
                var target = _official?.Target ?? new ReplayTarget(ReplaySongSource.Custom, _chart.Song.Config.Id,
                    (byte)_chart.Slot, ReplayVersions.WithJudgmentVersion(identity.ChartSha256,
                        profile.GameAssemblyHash, profile.MetadataHash, ReplayVersions.VersionTwoRulesSha256));
                _versionTwo = new ReplayVersionTwoGroundCapture(target, gameplayParameters, judge._vEA);
            }
            _allowVersionOne = allowVersionOne;
            return allowVersionOne || _versionTwo != null;
        }

        internal void ObserveVersionTwo(in ReplayNativeInputReceipt receipt)
        {
            if (_versionTwo != null && !_versionTwo.Observe(receipt))
                _versionTwo = null;
        }

        internal static void ObserveSkynoteAction(Il2Cpp_E._VD judge, double chartTimeMs)
        {
            var capture = _current;
            if (capture?._versionTwo != null && judge != null && capture._judge == judge.Pointer &&
                capture._ownerThread == Environment.CurrentManagedThreadId &&
                !capture._versionTwo.ObserveSkynoteAction(chartTimeMs))
                capture._versionTwo = null;
        }

        internal static void ObservePointer(ReplayPointerInputReceiver receiver, float displacement, double seconds)
        {
            var capture = _current;
            if (capture?._pointerObservation?.Matches(receiver) == true)
                capture.ObservePointer(displacement, seconds);
        }

        internal static void ObservePracticePointer(GameScene scene, float displacement, double seconds) =>
            ForPractice(scene)?.ObservePointer(displacement, seconds);

        private void ObservePointer(float displacement, double seconds)
        {
            if (_versionTwo == null || _practiceSealed || _practiceNeedsResume)
                return;

            try
            {
                if (_ownerThread != Environment.CurrentManagedThreadId || !OwnsSession() ||
                    (byte)Il2Cpp_E._VD._a != 2 || TimingGroupRuntime.IsPauseLayerActive())
                    return;
                var judge = GameScene._DN;
                float raw = BitConverter.Int32BitsToSingle(
                    Marshal.ReadInt32(judge.Pointer, NativeLayoutCatalog.SkyJudge.CursorRaw));
                float limited = BitConverter.Int32BitsToSingle(
                    Marshal.ReadInt32(judge.Pointer, NativeLayoutCatalog.SkyJudge.CursorX));
                if (!_versionTwo.ObservePointer(displacement, seconds, judge._vEA, raw, limited))
                    _versionTwo = null;
            }
            catch (Exception error)
            {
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
            Abort();
            return false;
        }

        internal void ObserveBeforeForcedCount(ulong tick, in ReplayCompletionSample sample)
        {
            _completionTick = tick;
            _canComplete = tick != 0 && OwnsSession() && _writer?.ObserveCompletionCandidate(_attempt, sample) == true;
        }

        internal void End(ulong tick, ReplayRunEnd end)
        {
            if (!ReferenceEquals(_current, this))
                return;
            if (OwnsSession() && _canComplete && tick == _completionTick && end == ReplayRunEnd.Natural)
            {
                DateTime completedUtc = DateTime.UtcNow;
                if (!TryPublishVersionTwo(completedUtc) && _allowVersionOne)
                {
                    string songId = _official?.Target.SongId ?? _chart.Song.Config.Id;
                    if (_writer.TryFinish(_attempt, end, songId, completedUtc, out Task<string> publication))
                        _publication = publication;
                }
            }
            Abort();
        }

        private bool TryPublishVersionTwo(DateTime completedUtc)
        {
            if (_versionTwo == null || _scene._jo is not { } owner || owner.Pointer == IntPtr.Zero ||
                ResultsScene._qrA?.Pointer != owner.Pointer)
                return false;

            GameResultV4 result = ResultsScene._gq;
            if (result.SongId.Value != (_official?.RuntimeSongId ?? _chart.Song.RuntimeSongId) ||
                result.Difficulty != (_official?.Difficulty ?? _chart.Difficulty))
                return false;
            var recorded = _versionTwo.Finish(new ReplayResultSummary(result.PlayerScore, result.MaxCombo,
                (byte)result.Lamp, (byte)result.CalculatedResultClear, result.CalculatedPaceValue,
                ReadJudgments(result.TapCounts), ReadJudgments(result.HoldCounts),
                ReadJudgments(result.SkyAreaCounts), ReadJudgments(result.FlickCounts)));
            if (recorded == null)
                return false;

            ReplayNativeWatch.Remember(recorded, owner.Pointer, result);
            string directory = ReplayLibrary.DirectoryPath;
            _publication = Task.Run(() => ReplayFile.PublishAutomatic(directory, recorded.Target.SongId, completedUtc,
                path => ReplayFile.WriteVersionTwo(path, recorded)));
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
            var scene = GameScene._xn;
            var judge = GameScene._DN;
            var player = LogicalNotePlayer._Qe;
            return scene != null && scene.Pointer == _scene.Pointer &&
                judge != null && (_judge == IntPtr.Zero || judge.Pointer == _judge) && player != null &&
                player.Pointer == _player && player._ve?.Pointer == _compiled;
        }

        private bool StillInstalled() =>
            _scene != null && _scene.gameObject.scene.isLoaded &&
            ChartRuntimeContext.IsActive && ReferenceEquals(ChartRuntimeContext.Current, _frame) &&
            (_official != null ? _official.Matches(GameScene._dN) : !_library.Retired);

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
                    capture.Abort();
            }
            catch (Exception error)
            {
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
            if (ResultsScene._qrA?.Pointer != _scene._jo?.Pointer || _scene._jo == null)
                return;
            End(_completionTick, ReplayRunEnd.Natural);
        }

        internal static void Tick()
        {
            if (_current != null && (!_current.StillInstalled() ||
                ReplayRecordingPreference.Current?.Enabled != true ||
                AutoplayRuntime.Enabled || AutoplayScoreGuard.UsedAutoplayThisChart))
                Stop();

            if (_publication is { IsCompleted: true })
            {
                var publication = _publication;
                _publication = null;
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
            _writer?.AbortAttempt(capture._attempt);
            try { capture._pointerObservation?.Dispose(); }
            catch (Exception error) { ChartExtMod.Log.Warning("[Replay] " + error.Message); }
            try { capture._subscription?.Dispose(); }
            catch (Exception error) { ChartExtMod.Log.Warning("[Replay] " + error.Message); }
            finally { capture._subscription = null; }
        }
    }
}
