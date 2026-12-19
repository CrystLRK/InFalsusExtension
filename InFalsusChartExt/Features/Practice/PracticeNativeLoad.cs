#if BEPINEX
extern alias GameCore;
#endif
using System;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Lifecycle;
using UnityEngine;
#if MELONLOADER
using IfceRef0008;
using IfceRef0063;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
#if LAYER_CANVAS
using SceneFlags = IfceRef0008.IfceRef0402;
#else
using SceneFlags = Il2Cpp.IfceRef0013;
#endif
#if LAYER_CANVAS
using TransitionLayer = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using TransitionLayer = Il2Cpp.SongTransitionLayer;
#endif
#elif BEPINEX
using IfceRef0009;
#if LAYER_CANVAS
using IfceRef0401;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using SceneFlags = GameCore::IfceRef0009.IfceRef0402;
using TransitionLayer = global::ifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using IfceRef0035;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using SceneFlags = GameCore::IfceRef0013;
using TransitionLayer = global::SongTransitionLayer;
#endif
#endif

namespace InFalsusChartExt
{
    /// <summary>Owns one free-play scene transfer and retains callbacks until native completion.</summary>
    internal sealed class PracticeNativeLoad : IDisposable
    {
        private readonly PracticeNativeTarget _target;
        private readonly IfceRef0064 _payload;
        private readonly bool _normal;
        [ThreadStatic] private static PracticeNativeLoad _installing;
        private readonly bool? _requestedMirror;
        internal bool? InstalledMirror { get; private set; }

        // The native compiler is synchronous inside this visit's _qk invocation.
        internal static void BindMirror(Il2Cppifapp.Game.LogicalNotePlayer player, string key, ref bool mirror)
        {
            var load = _installing;
            if (load == null || load._canceled || load.InstalledMirror.HasValue || player == null ||
                player.Pointer != Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028?.Pointer ||
                load.Scene == null || GameScene.IfceRef0034?.Pointer != load.Scene.Pointer ||
                !string.Equals(key, load._target.Key, StringComparison.Ordinal) || !load._target.Matches(GameScene.IfceRef0088))
                return;
            mirror = load._requestedMirror ?? mirror;
            load.InstalledMirror = mirror;
        }
        private readonly Il2CppSystem.Action<GameScene> _loaded, _completed;
        private OwnedNativeChartModel _model;
        private CustomSnapshotRoot _root;
        private TimingNoInputSkyVisualRuntime.DecorationHeads _skyHeads;
        private bool _submitted, _completedNative, _canceled;

        internal GameScene Scene { get; private set; }
        internal Exception Failure { get; private set; }
        internal bool IsReady => _completedNative && !_canceled && Failure == null && Scene != null;
        internal bool IsPending => _submitted && !_completedNative;

        internal PracticeNativeLoad(PracticeNativeTarget target, IfceRef0064 payload, PlaybackRange? slice, bool normal, bool? mirror = null)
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
                _root = target.PrepareModel(slice, out _skyHeads);
                _model = new OwnedNativeChartModel(_root.Native);
            }
        }

        internal bool Prepare() => !_canceled && (_model == null || _model.Advance());

        internal void Start(SongSelectScene source)
        {
            if (source == null || !source.gameObject.scene.isLoaded || source.IfceRef0056.Value != _payload.IfceRef0070.Id.Value ||
                source.IfceRef0057 != _payload.IfceRef0071 || TransitionLayer.IfceRef0127 == null || IfceRef0012.IfceRef0043.IfceRef0044 == null)
                throw new InvalidOperationException("Practice song selection is no longer current.");
            AssertCanSubmit();

            SongInfo song = _payload.IfceRef0070;
            GameScene.IfceRef0088 = OwnedCustomSceneFlow.CopyPayload(_payload);
            SongSelectScene.IfceRef0146 = OwnedCustomSceneFlow.CopyPayload(_payload);
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_song_id", song.BaseName);
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_song_diff_raw", ((byte)_payload.IfceRef0071).ToString());
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_encounter_id_raw", "0");
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_visual_flags_raw", "0");
            IfceRef0002.IfceRef0076.IfceRef0077.IfceRef0080((IfceRef0002.IfceRef0081)5, (IfceRef0002.IfceRef0033.IfceRef0082)8);
            IfceRef0012.IfceRef0043.IfceRef0044.IfceRef0130().TryGetResult(ref song, _payload.IfceRef0071, out GameResultV4 best);
            var layer = TransitionLayer.IfceRef0127;
            OwnedLoadingDifficultyAppearance.Clear();
#if LAYER_CANVAS
            LayerLoadingView.Clear();
#endif
            try
            {
                using (SongTitleFontFallback.PrepareLoadingTitle(layer, song, _payload.IfceRef0071, this))
                    layer.IfceRef0131(ref song, _payload.IfceRef0071, ref best, (SceneFlags)0);
#if LAYER_CANVAS
                LayerLoadingView.Begin(layer, song, _payload.IfceRef0071, this);
#endif
            }
            catch { SongTitleFontFallback.EndLoading(this); throw; }
            _submitted = true;
#if LAYER_CANVAS
            try { CoreScene.IfceRef0403.IfceRef0134<SongSelectScene, GameScene>((IfceRef0086)6, null, _loaded, _completed, null); }
#else
            try { CoreScene.IfceRef0084.IfceRef0134<SongSelectScene, GameScene>((IfceRef0086)6, null, _loaded, _completed, null); }
#endif
            catch { ClearUnsubmittedTransfer(); throw; }
        }

        internal void Restart(GameScene source, bool fromNativePause = false)
        {
            if (source == null || !source.gameObject.scene.isLoaded || source.enabled != fromNativePause ||
                GameScene.IfceRef0034?.Pointer != source.Pointer || !_target.Matches(GameScene.IfceRef0088) || source.IfceRef0136 == null)
                throw new InvalidOperationException("The practice source scene has already left.");
            AssertCanSubmit();

            GameScene.IfceRef0088 = OwnedCustomSceneFlow.CopyPayload(_payload);
            source.IfceRef0136.IfceRef0139(0);
            IfceRef0002.IfceRef0076.IfceRef0077.IfceRef0080((IfceRef0002.IfceRef0081)6, (IfceRef0002.IfceRef0033.IfceRef0082)8);
            _submitted = true;
#if LAYER_CANVAS
            try { CoreScene.IfceRef0403.IfceRef0134<GameScene, GameScene>((IfceRef0086)65, null, _loaded, _completed, null); }
#else
            try { CoreScene.IfceRef0084.IfceRef0134<GameScene, GameScene>((IfceRef0086)65, null, _loaded, _completed, null); }
#endif
            catch { ClearUnsubmittedTransfer(); throw; }
        }

        private void ClearUnsubmittedTransfer()
        {
#if LAYER_CANVAS
            LayerLoadingView.Finish(this, true);
#endif
            SongTitleFontFallback.EndLoading(this);
#if LAYER_CANVAS
            if (!CoreScene.IfceRef0404 && Scene == null)
#else
            if (!CoreScene.IfceRef0184 && Scene == null)
#endif
                _submitted = false;
        }

        private void AssertCanSubmit()
        {
#if LAYER_CANVAS
            if (_submitted || _canceled || !_target.Matches(_payload) || CoreScene.IfceRef0403 == null || CoreScene.IfceRef0404 ||
#else
            if (_submitted || _canceled || !_target.Matches(_payload) || CoreScene.IfceRef0084 == null || CoreScene.IfceRef0184 ||
#endif
                (_model != null && !_model.IsComplete))
                throw new InvalidOperationException("This native practice scene cannot start.");
        }

        private void OnLoaded(GameScene scene)
        {
            try
            {
                if (scene == null || GameScene.IfceRef0034?.Pointer != scene.Pointer || !_target.Matches(GameScene.IfceRef0088))
                    throw new InvalidOperationException("An unrelated scene arrived for the practice request.");
                Scene = scene;
                try
                {
                    if (_canceled) return;
                    if (_installing != null) throw new InvalidOperationException("Nested practice installation.");
                    try
                    {
                        _installing = _normal ? null : this;
                        _target.Install(scene, _root, _model, _skyHeads);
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
            catch (Exception error)
            {
#if LAYER_CANVAS
                LayerLoadingView.Finish(this, true);
#endif
                SongTitleFontFallback.EndLoading(this);
                Failure ??= error;
            }
        }

        private void OnCompleted(GameScene scene)
        {
            try
            {
                if (_canceled || Failure != null)
                    return;
                if (scene == null || Scene?.Pointer != scene.Pointer || !_target.Matches(GameScene.IfceRef0088))
                    throw new InvalidOperationException("Practice scene ownership changed before completion.");
                if (_normal)
                {
                    scene.enabled = true;
                    _target.ArmNormalRecording(scene);
                    var routine = new GameScene.IfceRef0137(0) { IfceRef0138 = scene };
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
#if LAYER_CANVAS
                LayerLoadingView.Finish(this, _canceled || Failure != null);
#endif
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
            _skyHeads = null;
        }

        public void Dispose()
        {
#if LAYER_CANVAS
            LayerLoadingView.Finish(this, true);
#endif
            SongTitleFontFallback.EndLoading(this);
            _canceled = true;
            if (!IsPending)
                ReleaseModel();
        }
    }
}
