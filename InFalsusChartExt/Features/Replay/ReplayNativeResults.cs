using System;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Data;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    internal sealed class ReplayNativeResults : IDisposable
    {
        private const string SceneId = "2e7ae588d8f524047bc76ff9c214696a";

        private static ReplayNativeResults _active;
        private readonly GameScene _source;
        private readonly SceneKey _sourceHandle;
        private readonly IntPtr _resultOwner;
        private readonly SongInfo _song;
        private readonly ChartDifficultyFlag _difficulty;
        private readonly ReplayResultSummary _summary;
        private readonly ReplayResultWrites _writes;
        private UnityAction<Scene, LoadSceneMode> _loaded;
        private UnityAction<Scene> _unloaded;
        private ResultsScene _scene;
        private IntPtr _jacketOwner;
        private SceneKey? _sceneHandle;
        private bool _submitted, _disposed, _validPresentation;

        internal bool Failed { get; private set; }
        internal bool FinishedStart { get; private set; }
        internal bool Unloaded { get; private set; }
        internal ResultsScene LiveScene => _scene != null && _scene.gameObject.scene.isLoaded &&
            _scene.gameObject.scene.IdentityKey() == _sceneHandle ? _scene : null;
        internal bool HasCurrentResult => _validPresentation && !Failed;
        internal static ReplayNativeResults ReadyOwner(ResultsScene scene) =>
            _active is { FinishedStart: true, Failed: false } request &&
            request.OwnsTarget(scene) ? request : null;

        private ReplayNativeResults(GameScene source, SongInfo song, ChartDifficultyFlag difficulty,
            ReplayResultSummary summary, ReplayResultWrites writes)
        {
            _source = source;
            _sourceHandle = source.gameObject.scene.IdentityKey();
            _resultOwner = source.IfceRef0272?.Pointer ?? IntPtr.Zero;
            _song = song;
            _difficulty = difficulty;
            _summary = summary;
            _writes = writes;
            if (_resultOwner == IntPtr.Zero || !summary.IsValid() || !MatchesSource())
                throw new InvalidOperationException("Replay result source is unavailable.");
        }

        internal static ReplayNativeResults Begin(GameScene source, SongInfo song, ChartDifficultyFlag difficulty,
            ReplayResultSummary summary)
        {
            if (_active != null || source == null)
                throw new InvalidOperationException("Another result request already exists or the source has left.");
            var request = new ReplayNativeResults(source, song, difficulty, summary,
                ReplayResultWrites.Prepare(song, difficulty));
            try
            {
                request._loaded = DelegateSupport.ConvertDelegate<UnityAction<Scene, LoadSceneMode>>(
                    new Action<Scene, LoadSceneMode>(request.OnLoaded));
                request._unloaded = DelegateSupport.ConvertDelegate<UnityAction<Scene>>(
                    new Action<Scene>(request.OnUnloaded));
                SceneManager.add_sceneLoaded(request._loaded);
                SceneManager.add_sceneUnloaded(request._unloaded);
                return _active = request;
            }
            catch
            {
                request.Dispose();
                throw;
            }
        }

        internal void Submit(bool early)
        {
            if (!ReferenceEquals(_active, this) || _submitted || !MatchesSource() || (int)GameScene.IfceRef0275() != 3)
                throw new InvalidOperationException("Replay GameScene is not ready for native completion.");
#if LAYER_CANVAS
            if (!ReplayNativeWatch.CanWatch(out var reason)) throw new InvalidOperationException(reason);
#endif
            _submitted = true;
            _source.IfceRef0331(early);
            if ((int)GameScene.IfceRef0275() == 3)
                throw new InvalidOperationException("Native completion did not accept this replay.");
        }

        private bool MatchesSource() => _source != null && _source.gameObject.scene.isLoaded &&
            _source.gameObject.scene.IdentityKey() == _sourceHandle && GameScene.IfceRef0034?.Pointer == _source.Pointer &&
            _source.IfceRef0272?.Pointer == _resultOwner && MatchesPayload(GameScene.IfceRef0088);

        private bool MatchesPayload(
#if MELONLOADER
            IfceRef0008.IfceRef0064
#else
            IfceRef0009.IfceRef0064
#endif
            payload) => payload != null && payload.IfceRef0117 == (IfceRef0012.IfceRef0167)3 && payload.IfceRef0116.Value <= 0 &&
            payload.IfceRef0070.Id.Value == _song.Id.Value && payload.IfceRef0071 == _difficulty &&
            string.Equals(payload.IfceRef0070.BaseName, _song.BaseName, StringComparison.Ordinal);

        private bool MatchesPublishedResult()
        {
            if (ResultsScene.IfceRef0332?.Pointer != _resultOwner || !MatchesPayload(ResultsScene.IfceRef0072))
                return false;
            var result = ResultsScene.IfceRef0047;
            return result.SongId.Value == _song.Id.Value && result.Difficulty == _difficulty;
        }

        private bool IsTargetScene(Scene scene) => _submitted && !_disposed && !Unloaded &&
            string.Equals(scene.name, SceneId, StringComparison.OrdinalIgnoreCase) &&
            (_sceneHandle == scene.IdentityKey() ||
                (!_sceneHandle.HasValue && (ResultsScene.IfceRef0332?.Pointer == _resultOwner ||
                    (MatchesSource() && (int)GameScene.IfceRef0275() == 4))));

        private void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                if (!IsTargetScene(scene) || _sceneHandle.HasValue)
                    return;
                _sceneHandle = scene.IdentityKey();
                var roots = new Il2CppSystem.Collections.Generic.List<GameObject>();
                scene.GetRootGameObjects(roots);
                for (int i = 0; i < roots.Count; i++)
                {
                    var root = roots[i];
                    if (root == null || !root.activeInHierarchy)
                        continue;
                    var candidate = root.GetComponent<ResultsScene>();
                    if (candidate == null || candidate.gameObject.scene.IdentityKey() != scene.IdentityKey())
                        continue;
                    if (_scene != null)
                        throw new InvalidOperationException("Native replay result controller is not unique.");
                    _scene = candidate;
                    _jacketOwner = candidate.resultsJacketContainer?.Pointer ?? IntPtr.Zero;
                    SpecialLevelRuntime.BindResults(candidate.resultsJacketContainer);
                }
                if (_scene == null || !MatchesPublishedResult())
                    throw new InvalidOperationException("Native replay result controller or payload did not match.");
            }
            catch (Exception error)
            {
                Fail("bind native ResultsScene", error);
            }
        }

        private void OnUnloaded(Scene scene)
        {
            if (_sceneHandle == scene.IdentityKey())
            {
                Unloaded = true;
                Dispose();
            }
        }

        internal static void CloseActive() => _active?.Dispose();

        private bool OwnsTarget(ResultsScene scene) => _submitted && !_disposed && !Unloaded &&
            scene != null && _scene != null && scene.Pointer == _scene.Pointer &&
            scene.gameObject.scene.IdentityKey() == _sceneHandle;

        internal bool OwnsJacket(ResultsJacketContainer jacket) => jacket != null &&
            _submitted && !_disposed && !Unloaded && _jacketOwner == jacket.Pointer &&
            jacket.gameObject.scene.IdentityKey() == _sceneHandle;

        // False means that only the verified playback result must skip Start.
        // An unrelated ResultsScene never enters the save protection scope.
        internal static bool BeforeStart(ResultsScene scene, out ReplayNativeResults request)
        {
            request = null;
            var active = _active;
            if (active == null || scene == null || !active.IsTargetScene(scene.gameObject.scene))
                return true;

            request = active;
            try
            {
                if (!active.OwnsTarget(scene) || active.Failed || active.FinishedStart || !active.MatchesPublishedResult())
                {
                    // Preserve the verified target for recovery even if sceneLoaded could not bind it.
                    active._sceneHandle ??= scene.gameObject.scene.IdentityKey();
                    active._scene ??= scene;
                    throw new InvalidOperationException("Replay ResultsScene.Start rejected: target binding is incomplete.");
                }

                active._writes.Enter();
                var result = ResultsScene.IfceRef0047;
                active.FillRecordedSummary(ref result);
                ResultsScene.IfceRef0047 = result;
                active._validPresentation = true;
                ChartExtMod.Log.Msg("[Replay] native ResultsScene.Start entered for recorded result.");
                return true;
            }
            catch (Exception error)
            {
                active._writes.Exit();
                active.Fail("prepare native ResultsScene.Start", error);
                return false;
            }
        }

        internal void AfterStart(ResultsScene scene)
        {
            _writes.Exit();
            if (Failed || !OwnsTarget(scene))
                return;
            AutoplayResultsDecorator.Apply(scene, "REPLAY");
            FinishedStart = true;
            ChartExtMod.Log.Msg("[Replay] native ResultsScene.Start completed.");
        }

        internal Exception EndStart(Exception error)
        {
            _writes.Exit();
            if (error == null)
                return null;
            Fail("native ResultsScene.Start", error);
            return null;
        }

        private void FillRecordedSummary(ref GameResultV4 result)
        {
            result.PlayerScore = _summary.Score;
            result.MaxCombo = _summary.MaxCombo;
            result.Lamp = (GameResultLamp)_summary.Lamp;
            result.CalculatedResultClear = (GameResultClear)_summary.Clear;
            result.CalculatedPaceValue = _summary.Pace;
            result.TapCounts = ToNative(_summary.Tap);
            result.HoldCounts = ToNative(_summary.Hold);
            result.SkyAreaCounts = ToNative(_summary.SkyArea);
            result.FlickCounts = ToNative(_summary.Flick);
        }

        private static JudgementTypeCount ToNative(in ReplayJudgments counts) => new()
        {
            None = counts.None,
            Miss = counts.Miss,
            NearEarly = counts.NearEarly,
            NearLate = counts.NearLate,
            PerfectEarly = counts.PerfectEarly,
            PerfectLate = counts.PerfectLate,
            Shiny = counts.Shiny
        };

        private void Fail(string stage, Exception error)
        {
            if (!Failed)
                ChartExtMod.Log.Warning("[Replay] " + stage + " failed. " + error);
            Failed = true;
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _writes.Exit();
            if (ReferenceEquals(_active, this))
                _active = null;
            try { if (_loaded != null) SceneManager.remove_sceneLoaded(_loaded); }
            finally
            {
                if (_unloaded != null) SceneManager.remove_sceneUnloaded(_unloaded);
                _loaded = null;
                _unloaded = null;
            }
        }
    }
}
