#if BEPINEX
extern alias GameCore;
#endif
using System;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Lifecycle;
using UnityEngine;
#if MELONLOADER
using Il2Cpp_b;
using Il2Cpp_d;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using SceneFlags = Il2Cpp._K;
using TransitionLayer = Il2Cpp.SongTransitionLayer;
#elif BEPINEX
using _b;
using _d;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using SceneFlags = GameCore::_K;
using TransitionLayer = global::SongTransitionLayer;
#endif

namespace InFalsusChartExt
{
    /// <summary>Owns one free-play scene transfer and retains callbacks until native completion.</summary>
    internal sealed class PracticeNativeLoad : IDisposable
    {
        private readonly PracticeNativeTarget _target;
        private readonly _nG _payload;
        private readonly bool _normal;
        [ThreadStatic] private static PracticeNativeLoad _installing;
        private readonly bool? _requestedMirror;
        internal bool? InstalledMirror { get; private set; }

        // The native compiler is synchronous inside this visit's _qk invocation.
        internal static void BindMirror(Il2Cppifapp.Game.LogicalNotePlayer player, string key, ref bool mirror)
        {
            var load = _installing;
            if (load == null || load._canceled || load.InstalledMirror.HasValue || player == null ||
                player.Pointer != Il2Cppifapp.Game.LogicalNotePlayer._Qe?.Pointer ||
                load.Scene == null || GameScene._xn?.Pointer != load.Scene.Pointer ||
                !string.Equals(key, load._target.Key, StringComparison.Ordinal) || !load._target.Matches(GameScene._dN))
                return;
            mirror = load._requestedMirror ?? mirror;
            load.InstalledMirror = mirror;
        }
        private readonly Il2CppSystem.Action<GameScene> _loaded, _completed;
        private OwnedNativeChartModel _model;
        private CustomSnapshotRoot _root;
        private bool _submitted, _completedNative, _canceled;

        internal GameScene Scene { get; private set; }
        internal Exception Failure { get; private set; }
        internal bool IsReady => _completedNative && !_canceled && Failure == null && Scene != null;
        internal bool IsPending => _submitted && !_completedNative;

        internal PracticeNativeLoad(PracticeNativeTarget target, _nG payload, PlaybackRange? slice, bool normal, bool? mirror = null)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            if (!target.Matches(payload))
                throw new InvalidOperationException("Practice load target does not match the selected chart.");
            _payload = OwnedCustomSceneFlow.CopyPayload(payload);
            _normal = normal;
            _requestedMirror = mirror;
            _loaded = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<GameScene>>(new Action<GameScene>(OnLoaded));
            _completed = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<GameScene>>(new Action<GameScene>(OnCompleted));
            if (target.IsCustom || slice.HasValue)
            {
                _root = target.PrepareModel(slice);
                _model = new OwnedNativeChartModel(_root.Native);
            }
        }

        internal bool Prepare() => !_canceled && (_model == null || _model.Advance());

        internal void Start(SongSelectScene source)
        {
            if (source == null || !source.gameObject.scene.isLoaded || source._sr.Value != _payload._LYA.Id.Value ||
                source._Sr != _payload._mYA || TransitionLayer._zB == null || Il2Cpp_K._NH._CEb == null)
                throw new InvalidOperationException("Practice song selection is no longer current.");
            AssertCanSubmit();

            SongInfo song = _payload._LYA;
            GameScene._dN = OwnedCustomSceneFlow.CopyPayload(_payload);
            SongSelectScene._xr = OwnedCustomSceneFlow.CopyPayload(_payload);
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_song_id", song.BaseName);
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_song_diff_raw", ((byte)_payload._mYA).ToString());
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_encounter_id_raw", "0");
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_visual_flags_raw", "0");
            Il2Cpp_J._zf._psA._oFA((Il2Cpp_J._fg)5, (Il2Cpp_J._IF._jF)8);
            Il2Cpp_K._NH._CEb._vNA().TryGetResult(ref song, _payload._mYA, out GameResultV4 best);
            var layer = TransitionLayer._zB;
            OwnedLoadingDifficultyAppearance.Clear();
            try
            {
                using (SongTitleFontFallback.PrepareLoadingTitle(layer, song, _payload._mYA, this))
                    layer._GA(ref song, _payload._mYA, ref best, (SceneFlags)0);
            }
            catch { SongTitleFontFallback.EndLoading(this); throw; }
            _submitted = true;
            try { CoreScene._c._Bj<SongSelectScene, GameScene>((_AB)6, null, _loaded, _completed, null); }
            catch { ClearUnsubmittedTransfer(); throw; }
        }

        internal void Restart(GameScene source, bool fromNativePause = false)
        {
            if (source == null || !source.gameObject.scene.isLoaded || source.enabled != fromNativePause ||
                GameScene._xn?.Pointer != source.Pointer || !_target.Matches(GameScene._dN) || source._gN == null)
                throw new InvalidOperationException("The practice source scene has already left.");
            AssertCanSubmit();

            GameScene._dN = OwnedCustomSceneFlow.CopyPayload(_payload);
            source._gN._kiA(0);
            Il2Cpp_J._zf._psA._oFA((Il2Cpp_J._fg)6, (Il2Cpp_J._IF._jF)8);
            _submitted = true;
            try { CoreScene._c._Bj<GameScene, GameScene>((_AB)65, null, _loaded, _completed, null); }
            catch { ClearUnsubmittedTransfer(); throw; }
        }

        private void ClearUnsubmittedTransfer()
        {
            SongTitleFontFallback.EndLoading(this);
            if (!CoreScene._C && Scene == null)
                _submitted = false;
        }

        private void AssertCanSubmit()
        {
            if (_submitted || _canceled || !_target.Matches(_payload) || CoreScene._c == null || CoreScene._C ||
                (_model != null && !_model.IsComplete))
                throw new InvalidOperationException("This native practice scene cannot start.");
        }

        private void OnLoaded(GameScene scene)
        {
            try
            {
                if (scene == null || GameScene._xn?.Pointer != scene.Pointer || !_target.Matches(GameScene._dN))
                    throw new InvalidOperationException("An unrelated scene arrived for the practice request.");
                Scene = scene;
                try
                {
                    if (_canceled) return;
                    if (_installing != null) throw new InvalidOperationException("Nested practice installation.");
                    try
                    {
                        _installing = _normal ? null : this;
                        _target.Install(scene, _root, _model);
                        if (_requestedMirror.HasValue && InstalledMirror != _requestedMirror)
                            throw new InvalidOperationException("Practice mirror was not bound to the requested chart.");
                    }
                    finally { _installing = null; }
                }
                finally
                {
                    // GameScene has finished Start. Install the chart and stop
                    // the original Update in the very same native callback.
                    scene.enabled = false;
                }
            }
            catch (Exception error) { SongTitleFontFallback.EndLoading(this); Failure ??= error; }
        }

        private void OnCompleted(GameScene scene)
        {
            try
            {
                if (_canceled || Failure != null)
                    return;
                if (scene == null || Scene?.Pointer != scene.Pointer || !_target.Matches(GameScene._dN))
                    throw new InvalidOperationException("Practice scene ownership changed before completion.");
                if (_normal)
                {
                    scene.enabled = true;
                    _target.ArmNormalRecording(scene);
                    var routine = new GameScene._UB(0) { _rO = scene };
                    scene.StartCoroutine(routine.Cast<Il2CppSystem.Collections.IEnumerator>());
                }
            }
            catch (Exception error)
            {
                if (scene != null && Scene?.Pointer == scene.Pointer)
                    scene.enabled = false;
                Failure ??= error;
            }
            finally
            {
                SongTitleFontFallback.EndLoading(this, !_canceled && Failure == null);
                _completedNative = true;
                ReleaseModel();
            }
        }

        private void ReleaseModel()
        {
            _model?.Dispose();
            _model = null;
            _root = null;
        }

        public void Dispose()
        {
            SongTitleFontFallback.EndLoading(this);
            _canceled = true;
            if (!IsPending)
                ReleaseModel();
        }
    }
}
