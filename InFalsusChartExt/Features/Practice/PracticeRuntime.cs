using System;
using UnityEngine;
using UnityEngine.UI;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Data;
using ifapp.Game.Input;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>Opens practice from free play or the current game's pause menu.</summary>
    internal static class PracticeRuntime
    {
        private static IIndependentChartVisit _visit;
        private static PracticeNativeVisit _native;
        private static string _notice;
        private static float _noticeExpiry;
        private static int _abandonedControl;
        private static GameObject _canvas;
        private static RuntimeCanvasUi.CanvasButton _practiceButton;
        private static Text _noticeText;
#if LAYER_CANVAS
        private static AutoplaySettingsPointer _pauseInput;
        private static RectTransform _practicePanel;
        private static bool _pauseFailed;
#else
        private static ReplayWatchPointer _practicePointer;
#endif

        internal static bool NativeAvailable =>
            ReplayNativeGroundReceipt.SupportsCurrentProfile() && CustomSongLaunchRoutes.IsReady;

        internal static bool BlocksHotReload => _native != null;

        internal static bool OwnsNativeGame => _native?.OwnsGameplay == true;
        internal static PracticeRateMetrics TrackMetrics(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            _native?.TrackMetrics(track);

        internal static PracticeScrollVisual ScrollFor(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            _native?.ScrollFor(track);
        internal static void PresentScroll(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            _native?.PresentScroll(track);

        internal static PlaybackRange? LineRange(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            _native?.LineRange(track);

        internal static bool OwnsScoreDisplay(GameScene scene) => _native?.OwnsScoreDisplay(scene) == true;
        internal static bool PracticeAutoplayActive => _native?.AutoplayActive == true;
        internal static bool AllowsTailGuard => _native?.AllowsTailGuard != false;
        internal static void StopFailedAutoplay(Exception failure) => _native?.FailAutoplay(failure);

        internal static bool OwnsAudioOffset(IntPtr controller, IntPtr channel) =>
            _native?.OwnsAudioOffset(controller, channel) == true;

        internal static void PreparePreviewFrame(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            _native?.PreparePreviewFrame(track);
        internal static void PublishPreviewFrame(Il2Cppifapp.Game.Scenes.Game.Track track, bool preview) =>
            _native?.PublishPreviewFrame(track, preview);
        internal static bool PreparingPreview => _native?.PreparingPreview == true;
        internal static ReplaySeekPreview PreviewForTrack(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            _native?.PreviewForTrack(track);
        internal static double? DisplayedPreviewTime() => _native?.DisplayedPreviewTime();
        internal static bool UsesPreviewOutput(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            _native?.UsesPreviewOutput(track) == true;
        internal static void FilterPreviewBuckets(Il2CppSystem.Collections.Generic.Dictionary<IfceRef0008.IfceRef0030,
            Il2Cppifapp.Game.Common.UnorderedListVal<int>> lists) => _native?.FilterPreviewBuckets(lists);

        internal static bool TryOpenDefault(IntPtr scene) =>
            scene != IntPtr.Zero && OptionsOverlay.DefaultPractice &&
            !StoryTransitionLaunchRuntime.StoryReplayMode && TryOpenNative(new SongSelectScene(scene));

        internal static void Tick()
        {
            try
            {
                if (_native != null)
                {
                    Offer(false);
                    if (!_native.Tick())
                        CloseNative();
                    return;
                }
                if (_visit != null)
                {
                    if (!_visit.Tick())
                        Close();
                    return;
                }

                var paused = CurrentPausedGame();
                Offer(paused != null);
#if LAYER_CANVAS
                _pauseInput?.Dispatch();
#else
                if (_practicePointer?.Read().Click == ReplayWatchPointer.Control.Play)
                {
                    if (!TryOpenPaused(paused))
                        Notice("当前曲目暂时无法进入练习。");
                }
#endif
            }
            catch (Exception failure)
            {
                HandleFailure(failure);
            }
        }

        private static GameScene CurrentPausedGame()
        {
            var scene = GameScene.IfceRef0034;
#if LAYER_CANVAS
            return ReadyPause(scene) && InputManager.Instance?.GetCurrentInputReceiverHead(true)?.Pointer ==
#else
            return ReadyPause(scene) && InputManager.Instance?.GetCurrentInputReceiverHead()?.Pointer ==
#endif
                scene.pauseLayer.Pointer ? scene : null;
        }

        internal static bool ReadyPause(GameScene scene)
        {
            if (scene == null || !scene.enabled || !scene.gameObject.scene.isLoaded ||
                GameScene.IfceRef0034?.Pointer != scene.Pointer || (int)GameScene.IfceRef0275() != 3 ||
#if LAYER_CANVAS
                CoreScene.IfceRef0404 || StoryTransitionLaunchRuntime.StoryReplayMode ||
#else
                CoreScene.IfceRef0184 || StoryTransitionLaunchRuntime.StoryReplayMode ||
#endif
                !PracticeNativeTarget.IsFreePlay(GameScene.IfceRef0088))
                return false;
            var pause = scene.pauseLayer;
            var judge = GameScene.IfceRef0224;
            return pause != null && pause.gameObject.activeInHierarchy && !pause.DisableInputEvents &&
                pause.resumeButton != null && pause.resumeButton.gameObject.activeInHierarchy &&
                judge != null && pause.IfceRef0324?.Pointer == judge.Pointer &&
                PracticeNativeFrame.SupportsJudge(judge) && NativeAvailable &&
                !ReplayNativeWatch.BlocksHotReload && !CustomSongLaunchRoutes.HasPendingChartLaunch;
        }

        private static bool TryOpenPaused(GameScene scene)
        {
            if (scene == null || CurrentPausedGame()?.Pointer != scene.Pointer)
                return false;
            var payload = GameScene.IfceRef0088;
            var target = PracticeNativeTarget.Capture(scene, payload);
            if (target == null)
                return false;
            _native = new PracticeNativeVisit(scene, payload, target);
            CustomRatingRun.Cancel();
            _notice = null;
            Offer(false);
            return true;
        }

        internal static void OnGUI()
        {
            _native?.ReadTextEvent();
            if (_abandonedControl != 0 && GUIUtility.hotControl == _abandonedControl)
                GUIUtility.hotControl = 0;
            _abandonedControl = 0;
            if (_visit == null)
                return;

            int previousDepth = GUI.depth;
            try
            {
                GUI.depth = -1350;
                if (!_visit.Draw())
                    Close();
            }
            catch (Exception failure)
            {
                HandleFailure(failure);
            }
            finally
            {
                GUI.depth = previousDepth;
            }
        }

        private static bool TryOpenNative(SongSelectScene selection)
        {
            if (!NativeAvailable || _visit != null || _native != null || selection == null || !TutorialFinished(selection) ||
#if LAYER_CANVAS
                ReplayNativeWatch.BlocksHotReload || CustomSongLaunchRoutes.HasPendingChartLaunch || CoreScene.IfceRef0404 ||
#else
                ReplayNativeWatch.BlocksHotReload || CustomSongLaunchRoutes.HasPendingChartLaunch || CoreScene.IfceRef0184 ||
#endif
                !PracticeCustomSelection.TryReadSelectedSlot(selection, out _, out _, out _))
                return false;
            var payload = OwnedCustomSongSelectFlow.PreparePayload(selection);
            var target = PracticeNativeTarget.Capture(selection, payload);
            if (target == null)
                return false;
            try
            {
                _native = new PracticeNativeVisit(selection, payload, target);
                _notice = null;
                Offer(false);
                return true;
            }
            catch (Exception error)
            {
                HandleFailure(error);
                return true;
            }
        }

        private static bool TutorialFinished(SongSelectScene selection)
        {
            if (selection == null || IfceRef0012.IfceRef0043.IfceRef0044 is not { } settings ||
#if LAYER_CANVAS
                !settings.IfceRef0150(TutorialFlagsV2.ShownQuickSettingsInGame))
                return false;
            return (byte)selection.IfceRef0057 switch
            {
                2 => settings.IfceRef0150(TutorialFlagsV2.EvoGameplayTutorialSeen),
                4 => settings.IfceRef0150(TutorialFlagsV2.UltGameplayTutorialSeen),
                8 => settings.IfceRef0150(TutorialFlagsV2.FbdGameplayTutorialSeen),
                _ => true
            };
#else
                !settings.IfceRef0150((TutorialFlags)256))
                return false;
            int difficultyTutorial = (byte)selection.IfceRef0057 switch { 2 => 4, 4 => 32, 8 => 64, _ => 0 };
            return difficultyTutorial == 0 || settings.IfceRef0150((TutorialFlags)difficultyTutorial);
#endif
        }

        private static void Offer(bool allowed)
        {
            bool showNotice = _notice != null && Time.unscaledTime < _noticeExpiry;
            if (_canvas == null && (allowed || showNotice))
            {
                var canvas = RuntimeCanvasUi.CreateCanvas("IFCE Practice pause", short.MaxValue - 2);
                _canvas = canvas.gameObject;
                var panel = RuntimeCanvasUi.CreatePanel(canvas.transform, new Vector2(136, 44),
                    new Vector2(-24, -24), new Color(0, 0, 0, .84f), Vector2.one, Vector2.one);
                _practiceButton = RuntimeCanvasUi.CreateButton(panel, "练习", new Vector2(128, 36), new Vector2(4, -4), null);
                var textPanel = RuntimeCanvasUi.CreatePanel(canvas.transform, new Vector2(414, 50),
                    new Vector2(0, 144), new Color(0, 0, 0, .84f), new Vector2(.5f, 0), new Vector2(.5f, 0));
                _noticeText = RuntimeCanvasUi.CreateText(textPanel, "", 16, new Vector2(390, 42), new Vector2(12, -4));
#if LAYER_CANVAS
                _practicePanel = panel;
                _practiceButton.OnClick = () =>
                {
                    var paused = CurrentPausedGame();
                    if (paused != null && _pauseInput?.Matches(paused.pauseLayer) == true && !TryOpenPaused(paused))
                        Notice("当前曲目暂时无法进入练习。");
                };
#else
                _practicePointer = new ReplayWatchPointer(position => RuntimeCanvasUi.Contains(_practiceButton, position)
                    ? ReplayWatchPointer.Control.Play : ReplayWatchPointer.Control.None);
#endif
            }
            if (_canvas == null)
                return;
#if LAYER_CANVAS
            var pause = allowed && Application.isFocused ? CurrentPausedGame()?.pauseLayer : null;
            if (_pauseInput != null && !_pauseInput.Matches(pause)) ReleasePause();
            if (pause == null) _pauseFailed = false;
            allowed = pause != null && !_pauseFailed;
#endif
            if (_practiceButton.Rect.parent.gameObject.activeSelf != allowed)
                _practiceButton.Rect.parent.gameObject.SetActive(allowed);
            var backdrop = _noticeText.transform.parent.gameObject;
            if (backdrop.activeSelf != showNotice)
                backdrop.SetActive(showNotice);
            if (showNotice && _noticeText.text != _notice)
                _noticeText.text = _notice;
#if LAYER_CANVAS
            if (allowed)
            {
                try
                {
                    _pauseInput ??= AutoplaySettingsPointer.ForPause(pause, pause.resumeButton, _practiceButton, _practicePanel)
                        ?? throw new InvalidOperationException("Pause button input unavailable");
                    _pauseInput.RefreshProjection();
                }
                catch (Exception error)
                {
                    _pauseFailed = true;
                    ReleasePause();
                    _practicePanel.gameObject.SetActive(false);
                    ChartExtMod.Log.Warning("[Practice] pause input: " + error);
                }
            }
#else
            _practicePointer.SetAvailable(allowed && Application.isFocused);
#endif
        }

        // A replay launcher may use this after matching its target in TryPrepare.
        // The visit factory is only called with a fresh source, chart and private
        // input lease. Its return value owns them; a null result leaves them here.
        internal static bool TryOpenSelectedChart(PracticeCustomSelection capture,
            Func<PracticeSelectionLease, PracticeChartRun, IntPtr, IIndependentChartVisit> create,
            out string error)
        {
            if (_visit != null || _native != null)
            {
                error = "An independent chart is already open.";
                return false;
            }
            if (capture == null || !capture.TryPrepare(out var source))
            {
                error = "The selected chart is no longer available.";
                return false;
            }
            return TryOpenPreparedChart(capture.SourceScene, source, create, out error);
        }

        private static bool TryOpenPreparedChart(SongSelectScene selection, PracticeChartSource source,
            Func<PracticeSelectionLease, PracticeChartRun, IntPtr, IIndependentChartVisit> create,
            out string error)
        {
            PracticeChartRun run = null;
            PracticeSelectionLease lease = null;
            try
            {
                ArgumentNullException.ThrowIfNull(create);
                IntPtr system = IfceRef0002.IfceRef0033.IfceRef0325.handle;
                if (system == IntPtr.Zero)
                {
                    error = "The audio system is still loading.";
                    return false;
                }
                if (!PracticeChartRun.TryOpen(source, system, out run, out error))
                {
                    error ??= "Could not open chart audio.";
                    return false;
                }
                source = null;
                lease = PracticeSelectionLease.Take(selection);
                if (lease == null)
                {
                    error = "The song selector lost input ownership.";
                    return false;
                }
                var visit = create(lease, run, system);
                if (visit == null)
                {
                    error = "The independent chart could not start.";
                    return false;
                }
                _visit = visit;
                run = null;
                lease = null;
                _notice = null;
                return true;
            }
            finally
            {
                try
                {
                    run?.Dispose();
                    source?.Dispose();
                }
                finally
                {
                    lease?.Dispose();
                }
            }
        }

#if LAYER_CANVAS
        private static void ReleasePause()
        {
            var input = _pauseInput;
            _pauseInput = null;
            input?.Dispose();
        }
#endif

        internal static void OnApplicationFocus(bool focus)
        {
            if (focus)
                return;
            try
            {
#if LAYER_CANVAS
                ReleasePause();
#endif
                _visit?.OnFocusLost();
                _native?.FocusLost();
            }
            catch (Exception failure)
            {
                HandleFailure(failure);
            }
        }

        internal static void Close()
        {
            CloseNative();
#if LAYER_CANVAS
            ReleasePause();
            _practicePanel = null;
            _pauseFailed = false;
#else
            _practicePointer?.Dispose();
            _practicePointer = null;
#endif
            if (_canvas != null)
                UnityEngine.Object.Destroy(_canvas);
            _canvas = null;
            var visit = _visit;
            _visit = null;
            if (visit == null)
                return;
            try
            {
                _abandonedControl = visit.CancelPointer();
                visit.Dispose();
            }
            catch (Exception failure)
            {
                ChartExtMod.Log.Warning("[Practice] Release failed: " + failure.Message);
            }
        }

        private static void CloseNative()
        {
            var native = _native;
            _native = null;
            native?.Dispose();
        }

        private static void Notice(string message)
        {
            _notice = message;
            _noticeExpiry = Time.unscaledTime + 4f;
        }

        private static void HandleFailure(Exception failure)
        {
            try
            {
                if (_native != null)
                    _native.FailAndReturn();
                else if (_visit != null)
                    Close();
            }
            catch (Exception error)
            {
                ChartExtMod.Log.Warning("[Practice] 退场失败：" + error);
                CloseNative();
            }
            ChartExtMod.Log.Warning("[Practice] " + failure);
            Notice("练习未能继续，详情见扩展日志。");
        }
    }
}
