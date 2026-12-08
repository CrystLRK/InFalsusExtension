using System;
using System.Threading.Tasks;
using Il2CppInterop.Runtime;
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

        private readonly GameScene _scene;
        private readonly ChartRuntimeFrame _frame;
        private readonly CustomLibraryGeneration _library;
        private readonly CustomChartPlan _chart;
        private readonly IntPtr _player, _compiled;
        private readonly int _ownerThread = Environment.CurrentManagedThreadId;
        private IntPtr _judge;
        private IDisposable _subscription;
        private IReplayPlayerAttempt<ReplayConsumedInput> _attempt;
        private ulong _completionTick;
        private bool _canComplete;

        private ReplayPlayerCapture(GameScene scene, ChartRuntimeFrame frame, CustomLibraryGeneration library,
            CustomChartLaunchRequest request, IntPtr player, IntPtr compiled)
        {
            _scene = scene;
            _frame = frame;
            _library = library;
            _chart = request.Chart;
            LaunchId = request.Id;
            _player = player;
            _compiled = compiled;
        }

        internal long LaunchId { get; }
        internal ChartRuntimeFrame Frame => _frame;
        internal ValidatedCustomChartBlueprint Blueprint =>
            _library.Library.TryGet(_chart.LogicalChartKey, out var chart) ? chart : null;
        internal static bool Available => _source != null;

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

                var capture = new ReplayPlayerCapture(target, frame, library, request,
                    player.Pointer, compiled.Pointer);
                _current = capture;
                var subscription = _source.Attach(target, capture);
                if (ReferenceEquals(_current, capture) && subscription != null)
                    capture._subscription = subscription;
                else
                {
                    subscription?.Dispose();
                    capture.Abort();
                }
            }
            catch (Exception error)
            {
                Stop();
                ChartExtMod.Log.Warning("[Replay] Cannot observe player attempt: " + error.Message);
            }
        }

        internal static bool TryGetNativeInputReceiptSink(IntPtr judge, out ReplayPlayerCapture capture,
            out IReplayNativeInputReceiptSink sink)
        {
            capture = _current;
            sink = null;
            if (capture?._subscription is not IReplayNativeInputReceiptSink observer ||
                judge == IntPtr.Zero || (capture._judge != IntPtr.Zero && capture._judge != judge) ||
                capture._ownerThread != Environment.CurrentManagedThreadId || !capture.OwnsSession() ||
                (byte)Il2Cpp_E._VD._a != 2 || TimingGroupRuntime.IsPauseLayerActive())
                return false;

            sink = observer;
            return true;
        }

        // The source calls this once immediately before the first accepted
        // gameplay phase, after native input initialization and access checks.
        internal bool TryBegin(string extensionRulesSha256, ReadOnlySpan<byte> gameplayParameters)
        {
            if (!OwnsSession() || _attempt != null)
                return false;
            var judge = GameScene._DN;
            var mode = judge._wEA;
            var score = judge._Lz();
            var profile = BuildProfile.Current;
            if (!profile.CoreAbiValidated || (byte)Il2Cpp_E._VD._a != 2 ||
                TimingGroupRuntime.IsPauseLayerActive() || mode == null ||
                IL2CPP.il2cpp_object_get_class(mode.Pointer) != Il2CppClassPointerStore<Il2Cpp_E._xe>.NativeClassPtr ||
                score == null || (byte)score._bCb != 3 || score._aCb ||
                !ReplayVersions.TryForCustom(_library, _chart, profile.GameAssemblyHash, profile.MetadataHash,
                    extensionRulesSha256, out var identity))
            {
                Abort();
                return false;
            }

            _judge = judge.Pointer;
            _writer ??= new ReplayAutoRecording<ReplayConsumedInput>(ReplayLibrary.DirectoryPath, ReplayConsumedInputCodec.Instance);
            _attempt = _writer.BeginPlayerAttempt(true, identity, gameplayParameters);
            if (_attempt == null || (_frame.Skynotes?.NativeIds.Count > 0 &&
                !SkynoteRuntime.TryAttachReplayCapture(_frame, judge, _writer, _attempt)))
            {
                Abort();
                return false;
            }
            return true;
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

        internal void ResumeAfterInputReset(double chartTimeMs)
        {
            if (!OwnsSession() || _attempt?.TryResumeAfterInputReset(chartTimeMs) != true)
                Abort();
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
            if (OwnsSession() && _canComplete && tick == _completionTick && end == ReplayRunEnd.Natural &&
                _writer.TryFinish(_attempt, end, out Task<string> publication))
                _publication = publication;
            Abort();
        }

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
            _scene != null && _scene.gameObject.scene.isLoaded && !_library.Retired &&
            ChartRuntimeContext.IsActive && ReferenceEquals(ChartRuntimeContext.Current, _frame);

        internal static void ObserveFrameEnd()
        {
            var capture = _current;
            if (capture?._subscription is not IReplayNativeInputReceiptSink observer)
                return;
            try
            {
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
        }

        internal static void Stop()
        {
            var capture = _current;
            _current = null;
            if (capture == null)
                return;
            _writer?.AbortAttempt(capture._attempt);
            try { capture._subscription?.Dispose(); }
            catch (Exception error) { ChartExtMod.Log.Warning("[Replay] " + error.Message); }
            finally { capture._subscription = null; }
        }
    }
}
