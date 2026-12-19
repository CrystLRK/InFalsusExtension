#if BEPINEX
extern alias GameCore;
#endif
using System;
using System.Buffers.Binary;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
using UnityEngine;
using Keyboard = UnityEngine.InputSystem.Keyboard;
#if MELONLOADER
using IfceRef0008;
using IfceRef0063;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.Game.UI;
#if LAYER_CANVAS
using UiSettingsLayer = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasSettingsLayer;
#else
using Il2Cppifapp.Game.UI.Settings;
#endif
using Il2Cppifapp.Game;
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
#else
using IfceRef0035;
#endif
using ifapp.Game;
using ifapp.Game.Data;
using ifapp.Game.Input;
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.Game.UI;
#if LAYER_CANVAS
using UiSettingsLayer = ifapp.Game.UI.LayerCanvas.LayerCanvasSettingsLayer;
#else
using ifapp.Game.UI.Settings;
#endif
#if LAYER_CANVAS
using SceneFlags = GameCore::IfceRef0009.IfceRef0402;
using TransitionLayer = global::ifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using SceneFlags = GameCore::IfceRef0013;
using TransitionLayer = global::SongTransitionLayer;
#endif
#endif

namespace InFalsusChartExt
{
    internal sealed partial class ReplayNativeWatch
    {
        private sealed class LastCompleted
        {
            internal readonly ReplayRecordedGame Game;
            internal readonly IntPtr ResultOwner;
            internal readonly ushort RuntimeSongId;
            internal readonly ChartDifficultyFlag Difficulty;
            internal readonly ulong PlayedAt;

            internal LastCompleted(ReplayRecordedGame game, IntPtr resultOwner, GameResultV4 result)
            {
                Game = game;
                ResultOwner = resultOwner;
                RuntimeSongId = result.SongId.Value;
                Difficulty = result.Difficulty;
                PlayedAt = result.SecondsSinceEpochUtc;
            }
        }

        private sealed class SettingsLaunch
        {
#if LAYER_CANVAS
            internal readonly IntPtr Save = WatchSave;
#endif
            internal readonly UiSettingsLayer Settings;
            internal readonly InputReceiver Source;
            internal readonly SceneKey SceneHandle;
            internal readonly ReplayRecordedGame Game;
            internal readonly double Deadline;

            internal SettingsLaunch(UiSettingsLayer settings, InputReceiver source, ReplayRecordedGame game)
            {
                Settings = settings;
                Source = source;
                SceneHandle = source.gameObject.scene.IdentityKey();
                Game = game;
                Deadline = Time.realtimeSinceStartupAsDouble + 5.0;
            }

            internal bool SourceIsLoaded => Source != null && Source.gameObject.scene.isLoaded &&
                Source.gameObject.scene.IdentityKey() == SceneHandle;
        }

        private static ReplayNativeWatch _current;
        private static SettingsLaunch _settingsLaunch;
        private static LastCompleted _lastCompleted;
        private static ResultsScene _retrySource;
        private static bool _shiftReleased;
        private static string _notice;
        private static double _noticeUntil;
        private static ReplayWatchView _view;
        private static bool _viewFailed;

        private readonly ReplayRecordedGame _game;
        private readonly SongInfo _song;
        private readonly ChartDifficultyFlag _difficulty;
        private readonly double _sensitivity;
        private readonly CustomChartLaunchRequest _request;
        private GameScene _scene;
        private IntPtr _hudOwner;
        private TransitionLayer _loadingLayer;
        private bool _loadingPresentation;
        private ReplayNativeWatchDriver _driver;
        private ReplayInputLease _input;
        private Il2CppSystem.Action<GameScene> _officialLoaded, _officialCompleted;
        private bool _officialLoadPending, _officialReady;
        private Il2CppSystem.Action<SongSelectScene> _returned;
        private ReplayNativeResults _results;
        private ReplayNativeWatch _retrySourceWatch;
        private bool _showingResults, _returning, _abortPending, _cursorReady;
        private bool _earlyExit, _resultsFailed;
        private bool _inputFailed;
        private double _nextInputAttempt;
        private double _transitionDeadline;
        private bool IsReady => _request != null ? _request.Phase == CustomChartLaunchPhase.Completed : _officialReady;
        private bool HasNativeLoad => _request?.HasNativeOwnership ?? _officialLoadPending;

        private ReplayNativeWatch(ReplayRecordedGame game, SongInfo song, ChartDifficultyFlag difficulty,
            double sensitivity, CustomChartLaunchRequest request)
        {
            _game = game;
            _song = song;
            _difficulty = difficulty;
            _sensitivity = sensitivity;
            _request = request;
        }

        internal static bool OwnsActiveGame => _current?._scene != null &&
            GameScene.IfceRef0034?.Pointer == _current._scene.Pointer;

        internal static bool BlocksHotReload => _current != null || _retiredLoad != null || _retiredUnload != null;
        internal static bool HasDifficultyPresentation => _current != null;

        internal static void BindCustomLoadingDifficulty(CustomChartLaunchRequest request, TransitionLayer layer)
        {
            var watch = _current;
            if (watch == null || !ReferenceEquals(watch._request, request))
                return;
            watch.BindLoadingDifficulty(layer);
        }

        internal static void CompleteCustomLoadingDifficulty(CustomChartLaunchRequest request)
        {
            var watch = _current;
            if (watch != null && ReferenceEquals(watch._request, request))
                watch._loadingPresentation = false;
        }

        private void BindLoadingDifficulty(TransitionLayer layer)
        {
            if (layer == null || !MatchesPayload(GameScene.IfceRef0088))
                throw new InvalidOperationException("Replay loading presentation has a different target.");
            _loadingLayer = layer;
            _loadingPresentation = true;
            SpecialLevelRuntime.BindTransition(layer);
        }

        private bool MatchesPayload(IfceRef0064 payload) => payload != null &&
            payload.IfceRef0070.Id.Value == _song.Id.Value && payload.IfceRef0071 == _difficulty &&
            string.Equals(payload.IfceRef0070.BaseName, _song.BaseName, StringComparison.Ordinal);

        internal static bool TryDifficultyPresentation(Component component, out bool owned,
            out SongInfo song, out int slot, out ChartDifficultyFlag difficulty)
        {
            owned = false;
            song = default;
            slot = -1;
            difficulty = default;
            var watch = _current;
            if (watch == null || component == null)
                return false;

            bool valid;
            switch (component)
            {
                case TransitionLayer layer:
                    owned = watch._loadingLayer != null && layer.Pointer == watch._loadingLayer.Pointer;
                    valid = owned && watch._loadingPresentation;
                    break;
                case SongInfoContainer hud:
                    var scene = watch._scene;
                    owned = scene != null && watch._hudOwner == hud.Pointer &&
                        scene.gameObject.scene.IdentityKey() == hud.gameObject.scene.IdentityKey();
                    valid = owned;
                    break;
                case ResultsJacketContainer jacket:
                    owned = watch._results?.OwnsJacket(jacket) == true;
                    valid = owned && watch._results.HasCurrentResult;
                    break;
                default:
                    return false;
            }

            if (!valid || SpecialLevelRuntime.SlotOf(watch._difficulty) != watch._game.Target.DifficultySlot)
                return false;
            song = watch._song;
            slot = watch._game.Target.DifficultySlot;
            difficulty = watch._difficulty;
            return true;
        }

        internal static bool OwnsJudge(IfceRef0010.IfceRef0026 judge) => _current?._driver?.Owns(judge) == true;

        internal static bool TryTakeSkynoteAction(IfceRef0010.IfceRef0026 judge, out bool action)
        {
            action = false;
            return _current?._driver?.TryTakeSkynoteAction(judge, out action) == true;
        }

        internal static void Remember(ReplayRecordedGame game, IntPtr resultOwner, GameResultV4 result)
        {
            _lastCompleted = new LastCompleted(game, resultOwner, result);
            ReplayDiagnostics.Message("snapshot=remembered");
        }

        internal static void ForgetRetry()
        {
            if (_lastCompleted != null || _retrySource != null)
                ReplayDiagnostics.Message("snapshot=cleared");
            _lastCompleted = null;
            _retrySource = null;
            _shiftReleased = false;
        }

        internal static void OnOriginalResultsReady(ResultsScene scene)
        {
            if (scene == null)
            {
                ForgetRetry();
                return;
            }
            _retrySource = scene;
            _shiftReleased = !IsLeftShiftPressed();
            ReplayDiagnostics.Finish("results");
            ReplayDiagnostics.Message($"results ready snapshot={_lastCompleted != null} shiftReleased={_shiftReleased}");
        }

        private static bool MatchesOriginalResult(LastCompleted last)
        {
            if (last.ResultOwner == IntPtr.Zero || ResultsScene.IfceRef0332?.Pointer != last.ResultOwner)
                return false;
            var result = ResultsScene.IfceRef0047;
            return result.SongId.Value == last.RuntimeSongId && result.Difficulty == last.Difficulty &&
                result.SecondsSinceEpochUtc == last.PlayedAt;
        }

        private static bool IsLeftShiftPressed() => Keyboard.current?.leftShiftKey.isPressed == true;

        internal static bool TryRetry(ResultsScene scene)
        {
            var result = ReplayNativeResults.ReadyOwner(scene);
            if (result != null)
            {
                var watch = _current;
                // Consume repeated clicks while the original scene is still unloading.
#if LAYER_CANVAS
                if (ReferenceEquals(watch?._results, result) && !CoreScene.IfceRef0404 &&
#else
                if (ReferenceEquals(watch?._results, result) && !CoreScene.IfceRef0184 &&
#endif
                    !TryStart(scene, watch._game, out string retryError, watch))
                    ShowNotice(retryError);
                return true;
            }

            var last = _lastCompleted;
            string reason = last == null ? "no-snapshot" : !_shiftReleased ? "await-release" :
                !IsLeftShiftPressed() ? "shift-up" : scene == null || _retrySource == null ? "no-result" :
                scene.Pointer != _retrySource.Pointer ? "wrong-scene" :
                !MatchesOriginalResult(last) ? "wrong-result" : null;
            if (reason != null)
            {
                ReplayDiagnostics.Message("retry=ordinary reason=" + reason);
                return false;
            }

            if (!TryStart(scene, last.Game, out string error))
            {
                ReplayDiagnostics.Message("retry=watch-start-failed");
                ShowNotice(error);
            }
            else ReplayDiagnostics.Message("retry=watch");
            return true;
        }

#if LAYER_CANVAS
        private readonly IntPtr _watchSave = WatchSave;
        internal static IntPtr WatchSave
        {
            get
            {
                try { return IfceRef0012.IfceRef0043.IfceRef0044?.Pointer ?? IntPtr.Zero; }
                catch { return IntPtr.Zero; }
            }
        }

        internal static bool CanWatch(out string reason)
        {
            reason = "无法确认当前存档模式，已取消观看。";
            try
            {
                var save = IfceRef0012.IfceRef0043.IfceRef0044;
                if (save == null) return false;
                if (save.IfceRef0418()) { reason = "街机模式暂不支持观看回放。"; return false; }
                if (_current != null && _current._watchSave != save.Pointer)
                { reason = "存档已切换，已取消观看。"; return false; }
                if (!BuildProfile.Current.SupportsFeature(VerifiedFeature.ReplayResultWrites) ||
                    !ReplayNativeGroundReceipt.SupportsCurrentProfile())
                { reason = "当前版本的回放结算保护不可用。"; return false; }
                ReplayResultWrites.EnsureInstalled();
                reason = null;
                return true;
            }
            catch (Exception error)
            {
                reason = "无法确认回放安全条件，已取消观看。";
                LogStartFailure("check replay mode", error);
                return false;
            }
        }
#endif
        internal static bool TryStartFromLibrary(ReplayRecordedGame game, out string error)
        {
            error = "请从选曲页或结算页打开扩展设置并观看回放。";
#if LAYER_CANVAS
            if (!CanWatch(out var detail)) { error = detail; return false; }
            var core = CoreScene.IfceRef0403;
            var settings = core?.layerCanvasSettingsLayer;
            if (_settingsLaunch != null || _current != null || core == null || CoreScene.IfceRef0404 ||
#else
            var core = CoreScene.IfceRef0084;
            var settings = core?.uiSettingsLayer;
            if (_settingsLaunch != null || _current != null || core == null || CoreScene.IfceRef0184 ||
#endif
                settings == null || !settings.gameObject.activeInHierarchy || CustomSongLaunchRoutes.HasReloadBlocker)
                return false;
            var source = FindSettingsSource(core, settings);
            if (source == null)
                return false;

            string stage = "validate imported replay";
            try
            {
                if (!TryResolve(game, out _, out _, out var official, out _, out error))
                    return false;
                stage = "verify imported official chart access";
                if (official != null && !official.TryGetPlayableSong(AccessFrom(source), out _))
                {
                    error = "当前存档无法开始该官谱难度。";
                    return false;
                }

                stage = "close replay settings";
                var pending = new SettingsLaunch(settings, source, game);
                if (!pending.SourceIsLoaded)
                {
                    error = "打开设置的界面已离开。";
                    return false;
                }
                _settingsLaunch = pending;
#if LAYER_CANVAS
                settings.IfceRef0415();
#else
                // This is the complete native _hG close sequence. The closing
                // tween releases the menu input before the replay starts.
                settings.IfceRef0190();
                settings.IfceRef0191?.Invoke();
                settings.IfceRef0191 = null;
#endif
                return true;
            }
            catch (Exception exception)
            {
                _settingsLaunch = null;
                error = "启动回放失败，详见扩展日志。";
                LogStartFailure(stage, exception);
                return false;
            }
        }

        private static InputReceiver FindSettingsSource(CoreScene core, UiSettingsLayer settings)
        {
            var input = InputManager.Instance;
            var stack = input?.inputOwnershipStack;
            int head = input?.inputOwnershipStackHead ?? -1;
            if (stack == null || head >= stack.Length)
                return null;
            for (int i = head; i >= 0; i--)
            {
                var owner = stack[i]?.Owner;
#if LAYER_CANVAS
                if (LayerSettingsInput.Shared(owner)) continue;
#endif
                if (owner == null || owner.Pointer == core.Pointer || owner.Pointer == settings.Pointer ||
                    owner.transform.IsChildOf(settings.transform))
                    continue;
                return owner.TryCast<SongSelectScene>() ?? (InputReceiver)owner.TryCast<ResultsScene>();
            }
            return null;
        }

        private static void StartAfterSettingsCloses()
        {
            var pending = _settingsLaunch;
            if (pending == null)
                return;
#if LAYER_CANVAS
            var core = CoreScene.IfceRef0403;
            if (pending.Save == IntPtr.Zero || pending.Save != WatchSave || !pending.SourceIsLoaded || pending.Settings == null || core == null || core.layerCanvasSettingsLayer?.Pointer != pending.Settings.Pointer ||
#else
            var core = CoreScene.IfceRef0084;
            if (!pending.SourceIsLoaded || core == null || core.uiSettingsLayer?.Pointer != pending.Settings.Pointer ||
#endif
                Time.realtimeSinceStartupAsDouble >= pending.Deadline)
            {
                _settingsLaunch = null;
                ShowNotice("设置关闭后未能回到原界面，已取消回放。");
                return;
            }
            var input = InputManager.Instance;
#if LAYER_CANVAS
            if (!Application.isFocused || pending.Settings.self.isActiveAndEnabled || CoreScene.IfceRef0404 ||
                RuntimeCanvasUi.PrimaryClickInFlight() || input?.GetCurrentInputReceiverHead(true)?.Pointer != pending.Source.Pointer)
#else
            if (pending.Settings.gameObject.activeInHierarchy || CoreScene.IfceRef0184 ||
                input?.GetCurrentInputReceiverHead()?.Pointer != pending.Source.Pointer)
#endif
                return;

            _settingsLaunch = null;
            string error;
            bool started = pending.Source switch
            {
                SongSelectScene selection => TryStart(selection, pending.Game, out error),
                ResultsScene results => TryStart(results, pending.Game, out error),
                _ => throw new InvalidOperationException("Unexpected replay settings source.")
            };
            if (!started)
                ShowNotice(error);
        }

        private static bool TryStart<TFromScene>(TFromScene source, ReplayRecordedGame game, out string error,
            ReplayNativeWatch previous = null)
            where TFromScene : MonoBehaviour
        {
            error = null;
#if LAYER_CANVAS
            if (!CanWatch(out error)) return false;
            if (!ReferenceEquals(_current, previous) || source == null || GameScene.IfceRef0034 != null || CoreScene.IfceRef0403 == null ||
#else
            if (!ReferenceEquals(_current, previous) || source == null || GameScene.IfceRef0034 != null || CoreScene.IfceRef0084 == null ||
#endif
                !ReplayNativeGroundReceipt.SupportsCurrentProfile() || CustomSongLaunchRoutes.HasPendingChartLaunch ||
                CustomLibraryReloadCoordinator.IsBusy)
            {
                error = "当前无法开始独立回放。";
                return false;
            }

            ReplayNativeWatch watch = null;
            string stage = "resolve replay identity";
            try
            {
                if (!TryResolve(game, out var chart, out var blueprint, out var official, out double sensitivity, out error))
                    return false;
                stage = "read replay song catalog";
                DataAccess access = AccessFrom(source);
                if (access == null)
                {
                    error = "找不到当前界面的曲库。";
                    return false;
                }

                SongInfo info;
                if (official != null)
                {
                    if (!official.TryGetPlayableSong(access, out info))
                    {
                        error = "当前存档无法开始该官谱难度。";
                        return false;
                    }
                }
                else if (!TryGetInstalledSong(access, chart.Song.RuntimeSongId, chart.Song.BaseName, out info))
                {
                    error = "当前曲库里的曲目和回放不匹配。";
                    return false;
                }

                stage = "prepare replay gameplay payload";
                var payload = new IfceRef0064();
                payload.IfceRef0147(info, official?.Difficulty ?? chart.Difficulty);
                payload.IfceRef0148();
                payload.IfceRef0117 = (IfceRef0012.IfceRef0167)3;
                var request = official == null
                    ? CustomChartLaunchRequest.Instantiate(source, chart, blueprint, anomalyEnabled: false)
                    : null;
                watch = new ReplayNativeWatch(game, info, official?.Difficulty ?? chart.Difficulty,
                    sensitivity, request);
                watch._replayChart = chart;
                watch._replayBlueprint = blueprint;
                watch._replayOfficial = official;
                watch._retrySourceWatch = previous;
                _viewFailed = false;
                _current = watch;
                stage = "submit replay gameplay transition";
                if (official != null)
                    watch.StartOfficial<TFromScene>(official, payload);
                else
                {
                    var start = OwnedCustomSceneFlow.PrepareLoad<TFromScene>(access, IfceRef0012.IfceRef0043.IfceRef0044, payload,
                        request, watch.OnLoadFailed, watch.BindScene, watch.TrackLoadedScene);
                    start(ref payload, (SceneFlags)0, blueprint.LibraryGeneration, null);
                }
                _retrySource = null;
                _shiftReleased = false;
                return true;
            }
            catch (Exception exception)
            {
                if (watch != null && ReferenceEquals(_current, watch))
                    watch.OnLoadFailed(stage, exception);
                else
                    LogStartFailure(stage, exception);
                error = "启动回放失败，详见扩展日志。";
                return false;
            }
        }

        internal static bool TryGetInstalledSong(DataAccess access, ushort runtimeSongId, string baseName, out SongInfo song)
        {
            song = null;
            var catalog = access?.SongData?.allSongInfo;
            if (catalog == null || runtimeSongId >= catalog.Length)
                return false;

            // The array indexer boxes the inline SongInfo value before wrapping it.
            var candidate = catalog[runtimeSongId];
            if (candidate == null || candidate.Id.Value != runtimeSongId ||
                !string.Equals(candidate.BaseName, baseName, StringComparison.Ordinal))
                return false;

            song = candidate;
            return true;
        }

        private static DataAccess AccessFrom(MonoBehaviour source) => source switch
        {
            SongSelectScene select => select.dataAccess,
            ResultsScene results => results.dataAccess,
            _ => null
        };

        private static bool TryResolve(ReplayRecordedGame game, out CustomChartPlan chart,
            out ValidatedCustomChartBlueprint blueprint, out ReplayOfficialChart official,
            out double sensitivity, out string error)
        {
            chart = null;
            blueprint = null;
            official = null;
            sensitivity = default;
            var profile = BuildProfile.Current;
            if (game != null && ReplayVersions.KnownBuildMismatch(game.Target.Version.JudgmentSha256,
                profile.GameAssemblyHash, profile.MetadataHash, out error))
                return false;
            if (game?.Target.Source == ReplaySongSource.Official)
            {
                error = "找不到录制时的官谱或难度。";
                return ReplayOfficialChart.TryForPlayback(game.Target, out official) &&
                    CheckPlaybackIdentity(game, official.Target, out sensitivity, out error);
            }
            error = "当前播放入口需要已安装的同 ID 自制谱和录制时的难度。";
            var generation = CustomSongRuntime.Generations.Active;
            if (game?.Target.Source != ReplaySongSource.Custom || generation == null || generation.Retired)
                return false;

            foreach (var pack in generation.Library.Plan.Packs)
            foreach (var song in pack.Songs)
            {
                if (!string.Equals(song.Config.Id, game.Target.SongId, StringComparison.Ordinal))
                    continue;
                foreach (var candidate in song.Charts)
                    if (candidate.Slot == game.Target.DifficultySlot)
                    {
                        if (chart != null)
                            return false;
                        chart = candidate;
                    }
            }
            if (chart == null || !CustomSongRuntime.TryGetValidatedChart(chart, out blueprint) ||
                blueprint.LibraryGeneration != generation.Number ||
                !ReplayVersions.TryForCustom(generation, chart, profile.GameAssemblyHash, profile.MetadataHash,
                    ReplayVersions.VersionTwoRulesSha256, out var version))
                return false;

            var expected = new ReplayTarget(ReplaySongSource.Custom, chart.Song.Config.Id, (byte)chart.Slot, version);
            return CheckPlaybackIdentity(game, expected, out sensitivity, out error);
        }

        private static bool CheckPlaybackIdentity(ReplayRecordedGame game, in ReplayTarget expected,
            out double sensitivity, out string error)
        {
            sensitivity = default;
            var parameters = game.GameplayParameters.Span;
            var prefix = ReplayPrivateChartWatch.GroundParameters;
            if (parameters.Length != prefix.Length + sizeof(double) || !parameters[..prefix.Length].SequenceEqual(prefix))
            {
                error = ReplayLibrary.Explain(ReplayReadStatus.IncompatibleGameplayParameters);
                return false;
            }
            var status = game.Compare(expected, parameters);
            if (status != ReplayReadStatus.Success)
            {
                error = status == ReplayReadStatus.IncompatibleJudgment
                    ? "判定版本不兼容，无法确认录制时的游戏版本。"
                    : ReplayLibrary.Explain(status);
                return false;
            }
            sensitivity = BinaryPrimitives.ReadDoubleLittleEndian(parameters[prefix.Length..]);
            if (!double.IsFinite(sensitivity) || sensitivity <= 0)
            {
                error = ReplayLibrary.Explain(ReplayReadStatus.IncompatibleGameplayParameters);
                return false;
            }
            error = null;
            return true;
        }

        private void StartOfficial<TFromScene>(ReplayOfficialChart chart, IfceRef0064 payload)
            where TFromScene : MonoBehaviour
        {
#if LAYER_CANVAS
            var core = CoreScene.IfceRef0403;
#else
            var core = CoreScene.IfceRef0084;
#endif
            var settings = IfceRef0012.IfceRef0043.IfceRef0044;
            var transition = TransitionLayer.IfceRef0127;
            if (core == null || settings == null || transition == null || !chart.Matches(payload))
                throw new InvalidOperationException("Official replay load context changed.");

            _officialLoaded = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<GameScene>>(
                new Action<GameScene>(scene =>
                {
                    try
                    {
                        TrackLoadedScene(scene);
                        if (!chart.Matches(GameScene.IfceRef0088))
                            throw new InvalidOperationException("Official replay loaded a different chart.");
                        var model = IfceRef0065.IfceRef0318(chart.Key);
                        scene.IfceRef0128(chart.Key, model);
                        BindScene(scene);
                    }
                    catch (Exception error) { OnLoadFailed("initialize official playback scene", error); }
                }));
            _officialCompleted = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<GameScene>>(
                new Action<GameScene>(scene =>
                {
                    _officialLoadPending = false;
                    _loadingPresentation = false;
                    if (!ReferenceEquals(_current, this) || _abortPending)
                    {
#if LAYER_CANVAS
                        LayerLoadingView.Finish(this, true);
#endif
                        return;
                    }
                    try
                    {
                        if (scene == null || scene.Pointer != _scene?.Pointer || _driver == null)
                            throw new InvalidOperationException("Official replay did not bind its game scene.");
                        scene.IfceRef0129();
#if LAYER_CANVAS
                        LayerLoadingView.Finish(this, false);
#endif
                        _officialReady = true;
                    }
                    catch (Exception error) { OnLoadFailed("complete official playback transition", error); }
                }));

            // The standard free-play branch of _wA uses its payload, best-result
            // read, normal loading banner and the two instance callbacks.
            GameScene.IfceRef0088 = OwnedCustomSceneFlow.CopyPayload(payload);
            SongInfo song = payload.IfceRef0070;
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_song_id", song.BaseName);
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_song_diff_raw", ((byte)chart.Difficulty).ToString());
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_encounter_id_raw", "0");
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_visual_flags_raw", "0");
            settings.IfceRef0130().TryGetResult(ref song, chart.Difficulty, out GameResultV4 best);
            OwnedLoadingDifficultyAppearance.Clear();
#if LAYER_CANVAS
            LayerLoadingView.Clear();
#endif
            BindLoadingDifficulty(transition);
            transition.IfceRef0131(ref song, chart.Difficulty, ref best, (SceneFlags)0);
#if LAYER_CANVAS
            LayerLoadingView.Begin(transition, song, chart.Difficulty, this);
#endif
            _officialLoadPending = true;
            _transitionDeadline = Time.realtimeSinceStartupAsDouble + 45.0;
            try
            {
                core.IfceRef0134<TFromScene, GameScene>((IfceRef0086)6, null, _officialLoaded, _officialCompleted, null);
                payload.IfceRef0135();
            }
            catch
            {
#if LAYER_CANVAS
                LayerLoadingView.Finish(this, true);
#endif
                _officialLoadPending = false;
                throw;
            }
        }

        private void TrackLoadedScene(GameScene scene)
        {
            if (!ReferenceEquals(this, _current) || scene == null || !MatchesPayload(GameScene.IfceRef0088))
                throw new InvalidOperationException("Replay scene arrived after its request was canceled.");
            _scene = scene;
            _retrySourceWatch = null;
            _hudOwner = scene.songInfoContainer?.Pointer ?? IntPtr.Zero;
            SpecialLevelRuntime.BindHud(scene.songInfoContainer);
        }

        private void BindScene(GameScene scene)
        {
            if (!ReferenceEquals(this, _current) || scene == null || _scene?.Pointer != scene.Pointer)
                throw new InvalidOperationException("Unexpected replay render scene.");

            scene.enabled = false;
            _driver = new ReplayNativeWatchDriver(scene, _game, _sensitivity);
            _cursorReady = false;
        }

        private static void LogStartFailure(string stage, Exception error) =>
            ChartExtMod.Log.Warning("[Replay] " + stage + " failed. " + error);

        private void OnLoadFailed(Exception error) => OnLoadFailed("initialize custom playback scene", error);

        private void OnLoadFailed(string stage, Exception error)
        {
            if (!ReferenceEquals(this, _current))
                return;
#if LAYER_CANVAS
            LayerLoadingView.Finish(this, true);
#endif
            LogStartFailure(stage, error);
            _loadingPresentation = false;
            if (_scene != null)
            {
                _scene.enabled = false;
                _abortPending = true;
            }
            else
            {
                ShowNotice("回放加载失败，详见扩展日志。");
                var source = _retrySourceWatch;
                _retrySourceWatch = null;
#if LAYER_CANVAS
                _current = !HasNativeLoad && !CoreScene.IfceRef0404 && source?._results?.LiveScene != null
#else
                _current = !HasNativeLoad && !CoreScene.IfceRef0184 && source?._results?.LiveScene != null
#endif
                    ? source : null;
            }
        }

        internal static void Tick()
        {
            try { Advance(); }
            finally { RefreshView(); }
        }

        private static void Advance()
        {
            AdvanceRetiredSeek();
            if (_retrySource != null && !IsLeftShiftPressed())
            {
                if (!_shiftReleased) ReplayDiagnostics.Message("results shiftReleased=true");
                _shiftReleased = true;
            }
            StartAfterSettingsCloses();

            var watch = _current;
            if (watch == null)
                return;

            if (watch._officialLoadPending && Time.realtimeSinceStartupAsDouble >= watch._transitionDeadline &&
#if LAYER_CANVAS
                !CoreScene.IfceRef0404)
#else
                !CoreScene.IfceRef0184)
#endif
            {
                watch._officialLoadPending = false;
                watch.OnLoadFailed("wait for official playback scene", new TimeoutException("Official replay load did not complete."));
            }

            if (watch._showingResults)
            {
                watch.AdvanceResults();
                return;
            }

            if (watch._abortPending && !watch.HasNativeLoad)
            {
                watch.FinishPlayback(true, "回放未能继续，正在尝试进入结算。");
                return;
            }

            try
            {
                if (watch._driver == null || !watch.IsReady)
                {
                    if (watch.IsTransferringReplay)
                    {
                        if (_view?.ReadControls(watch._input?.IsCurrent == true).Exit == true)
                            watch.ExitFromControls();
                        if (!watch._showingResults)
                            watch.AdvanceSeek();
                    }
                    return;
                }
                watch.EnsureInput();
                bool ownsInput = watch._input?.IsCurrent == true;
                if (ownsInput && !watch._cursorReady && OwnsActiveGame && !watch._scene.enabled)
                {
                    UnlockCursor();
                    watch._cursorReady = true;
                    ChartExtMod.Log.Msg($"[Replay] cursor prepared for scene {watch._scene.gameObject.scene.IdentityKey()}.");
                }
                bool editingControl = _view?.CapturesEscape == true;
                var controls = _view?.ReadControls(ownsInput && watch._cursorReady) ?? default;
                bool rawEscape = !editingControl && Keyboard.current?.escapeKey.wasPressedThisFrame == true;
#if LAYER_CANVAS
                rawEscape &= ownsInput && Application.isFocused;
#endif
                if (rawEscape && watch._rateAudio?.Preparing == true)
                    controls = controls with { Escape = true };
                if ((rawEscape && watch._rateAudio?.Preparing != true) ||
                    controls.Exit)
                    watch.ExitFromControls();
                else if (watch.UpdateTimeline(controls))
                    return;
                else
                {
                    bool complete = watch._driver.Tick(watch.PlaybackBoundary, out bool reachedBoundary);
                    if (complete) watch.HoldPlaybackAtEnd();
                    else if (reachedBoundary) watch.PauseAtPlaybackBoundary();
                    else if (watch._rateAudio?.Underrun == true)
                    {
                        watch.PauseTimeline();
                        ShowNotice("回放音频准备不及，暂停于最后已排程位置。");
                    }
                    else watch.ObserveRateVideo();
                }
            }
            catch (Exception error)
            {
                LogStartFailure("drive replay playback", error);
                watch.FinishPlayback(true, "回放未能继续，正在尝试进入结算。");
            }
        }

        private void FinishPlayback(bool early, string message)
        {
            if (_showingResults)
                return;
            RetireSeek();
            if (!OwnsActiveGame)
            {
#if LAYER_CANVAS
                LayerLoadingView.Finish(this, true);
#endif
                ShowNotice("回放场景已离开。");
                ReleaseInput();
                _current = null;
                return;
            }
            _showingResults = true;
            _earlyExit = early;
            _abortPending = false;
            _driver = null;
            _transitionDeadline = Time.realtimeSinceStartupAsDouble + 25;
            if (!string.IsNullOrEmpty(message))
                ShowNotice(message);
        }

        private void AdvanceResults()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (_returning)
            {
#if LAYER_CANVAS
                if (!CoreScene.IfceRef0404 && now >= _transitionDeadline)
#else
                if (!CoreScene.IfceRef0184 && now >= _transitionDeadline)
#endif
                {
                    ShowNotice("返回选曲超时，详见扩展日志。");
                    EndWatch();
                }
                return;
            }
            var results = _results;
            if (results?.Unloaded == true)
            {
                EndWatch();
                return;
            }
            if (results?.FinishedStart == true)
                return;

            if (_view?.PointerInFlight == true || RuntimeCanvasUi.PrimaryClickInFlight())
                return;
            ReleaseInput();

            if (_resultsFailed || results?.Failed == true || now >= _transitionDeadline)
            {
#if LAYER_CANVAS
                if (!CoreScene.IfceRef0404)
                    RecoverFromResults();
                return;
            }
            if (results != null || CoreScene.IfceRef0404)
#else
                if (!CoreScene.IfceRef0184)
                    RecoverFromResults();
                return;
            }
            if (results != null || CoreScene.IfceRef0184)
#endif
                return;
            if (!OwnsActiveGame)
            {
                EndWatch();
                return;
            }
            if (!IsReady || (int)GameScene.IfceRef0275() != 3)
                return;

            try
            {
#if LAYER_CANVAS
                if (!CanWatch(out var reason)) throw new InvalidOperationException(reason);
#endif
                _results = ReplayNativeResults.Begin(_scene, _song, _difficulty, _game.Result);
                _transitionDeadline = now + 45;
                _results.Submit(_earlyExit);
            }
            catch (Exception error)
            {
                _resultsFailed = true;
                LogStartFailure("submit native replay results", error);
            }
        }

        private void RecoverFromResults()
        {
#if LAYER_CANVAS
            var core = CoreScene.IfceRef0403;
#else
            var core = CoreScene.IfceRef0084;
#endif
            var resultScene = _results?.LiveScene;
            if (core == null || (resultScene == null && !OwnsActiveGame))
            {
                ShowNotice("回放结算未能完成，详见扩展日志。");
                EndWatch();
                return;
            }

            _returning = true;
            _transitionDeadline = Time.realtimeSinceStartupAsDouble + 30;
            try
            {
                _returned = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<SongSelectScene>>(
                    new Action<SongSelectScene>(OnReturned));
                if (resultScene != null)
                    core.IfceRef0134<ResultsScene, SongSelectScene>((IfceRef0086)0, null, _returned, null, null);
                else
                    core.IfceRef0134<GameScene, SongSelectScene>((IfceRef0086)0, null, _returned, null, null);
                ShowNotice("回放结算未能完成，正在返回选曲。");
            }
            catch (Exception error)
            {
                LogStartFailure("recover native replay results", error);
                ShowNotice("无法恢复回放结算，详见扩展日志。");
                EndWatch();
            }
        }

        private void EndWatch()
        {
#if LAYER_CANVAS
            LayerLoadingView.Finish(this, true);
#endif
            RetireSeek();
            ReleaseInput();
            RetireResults();
            _driver = null;
            _scene = null;
            if (ReferenceEquals(_current, this))
                _current = null;
        }

        private void EnsureInput()
        {
            if (_inputFailed || _input?.IsCurrent == true)
                return;
            if (Time.realtimeSinceStartupAsDouble < _nextInputAttempt)
                return;
            _nextInputAttempt = Time.realtimeSinceStartupAsDouble + .25;
            ReleaseInput();
            try { _input = ReplayInputLease.TakeForWatch(_scene); }
            catch (Exception error)
            {
                _inputFailed = true;
                LogStartFailure("own replay input", error);
            }
        }

        private void ReleaseInput()
        {
            var lease = _input;
            _input = null;
            if (lease == null)
                return;
            try { lease.Dispose(); }
            catch (Exception error) { LogStartFailure("release replay input", error); }
        }

        private static void UnlockCursor()
        {
#if MELONLOADER
            Il2Cppifapp.Game.Input.InputManager.CursorLockMode = (Il2Cppifapp.Game.Input.InputManager.CursorMode)0;
#else
            ifapp.Game.Input.InputManager.CursorLockMode = (ifapp.Game.Input.InputManager.CursorMode)0;
#endif
        }

        private void OnReturned(SongSelectScene scene)
        {
            if (!ReferenceEquals(this, _current))
                return;
            EndWatch();
            try
            {
                if (scene != null)
                    scene.IfceRef0129();
            }
            catch (Exception error) { LogStartFailure("restore song selection", error); }
        }

        private static void ShowNotice(string message)
        {
            _notice = message;
            _noticeUntil = Time.realtimeSinceStartupAsDouble + 6.0;
        }

        private static void RefreshView()
        {
            var watch = _current;
            bool showingResults = watch?._showingResults == true;
            bool playing = watch?._scene != null && watch.IsReady && !showingResults;
            bool transferring = watch?.IsTransferringReplay == true && !showingResults;
            string notice = Time.realtimeSinceStartupAsDouble < _noticeUntil ? _notice : null;
            if (_viewFailed)
                return;
            try
            {
                if (!playing && !transferring && notice == null)
                {
                    _view?.Dispose();
                    _view = null;
                    return;
                }
                _view ??= new ReplayWatchView();
                _view.Refresh(playing || transferring,
                    (playing || transferring) && watch._input?.IsCurrent == true &&
                        (watch._cursorReady || transferring),
                    watch?._rateAudio?.Preparing == true
                        ? $"准备加速音频 {watch._rateAudio.Progress}%  ·  Esc 取消" : notice,
                    watch?.PositionMs ?? 0d, watch?.DurationMs ?? 0d,
                    playing && watch.CanMoveTimeline,
                    playing && (watch._seekStep == SeekStep.Playing || watch.CanResumeTimeline),
                    watch?.ControlState ?? ReplayWatchView.Playback.Paused,
                    watch?._appliedRate ?? 1m, watch?._requestedRate ?? 1m,
                    watch?._game != null ? PlaybackRanges.ChartKey.From(watch._game.Target) : null);
            }
            catch (Exception error)
            {
                _viewFailed = true;
                LogStartFailure("display replay controls", error);
                _view?.Dispose();
                _view = null;
            }
        }

        internal static void Close()
        {
            _settingsLaunch = null;
#if LAYER_CANVAS
            LayerLoadingView.Finish(_current, true);
#endif
            _current?.RetireSeek();
            _current?.ReleaseInput();
            _current?.RetireResults();
            try { ReplayNativeResults.CloseActive(); }
            catch (Exception error) { LogStartFailure("close remaining replay result", error); }
            _current = null;
            _notice = null;
            _noticeUntil = 0;
            try { _view?.Dispose(); }
            catch (Exception error) { ChartExtMod.Log.Warning("[Replay] " + error.Message); }
            finally { _view = null; _viewFailed = false; }
        }

        private void RetireResults()
        {
            var results = _results;
            _results = null;
            try { results?.Dispose(); }
            catch (Exception error) { LogStartFailure("retire native replay results", error); }
        }
    }
}
