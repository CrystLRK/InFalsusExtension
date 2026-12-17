#if BEPINEX
extern alias GameCore;
#endif
using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
using UnityEngine;
using UnityEngine.SceneManagement;
#if MELONLOADER
using IfceRef0008;
using IfceRef0063;
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using IfceRef0009;
#if LAYER_CANVAS
using IfceRef0401;
#else
using IfceRef0035;
#endif
using ifapp.Game;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    internal sealed partial class ReplayNativeWatch
    {
        private const string ReplayEndedNotice = "回放已结束";

        private enum SeekStep
        {
            Playing, Paused, Ended, PrepareReplacement, Unload, Load, Bind, Restore, Present, Schedule
        }

        private ReplaySeekTimeline _timeline;
        private PlaybackRange? _playbackRange;
        private ReplaySeekAudio _seekAudio;
        private ReplaySeekPreview _seekPreview;
        private SeekStep _seekStep;
        private double _selectedMs, _frozenMs, _seekDeadline;
        private bool _restored, _framePresented, _exitRequested, _videoQueued, _videoBeforeStart;
        private int _seekLimit;
        private bool _pausePending, _resumeAfterPause, _replaceAudioOnResume;
        private int _previewTrackFrame = -1, _previewBucketsFrame = -1;
        private bool _previewOwnsOutput, _previewRequested, _rangeCursorPreview;
        private double _failedPreviewMs = double.NaN;
        private CustomChartPlan _replayChart;
        private ValidatedCustomChartBlueprint _replayBlueprint;
        private ReplayOfficialChart _replayOfficial;
        private CustomChartLaunchRequest _replacement;
        private IfceRef0064 _replacementPayload;
        private OwnedCustomLibrarySceneUnload _seekUnload;
        private OwnedCustomLibrarySceneLoad _seekLoad;
        private Scene _oldReplayScene;
        private static OwnedCustomLibrarySceneLoad _retiredLoad;
        private static OwnedCustomLibrarySceneUnload _retiredUnload;
        private VideoBackgroundRuntime _seekVideo;
        private string _videoPath;
        private double _videoSourceSeconds, _videoChartMs, _videoLength;

        private double DurationMs => (_timeline ??= new ReplaySeekTimeline(_game)).DurationMs;
        private double? PlaybackBoundary => _playbackRange is { } range && range.EndMs < DurationMs ? range.EndMs : null;
        private double PositionMs => _seekStep == SeekStep.Playing ? _driver?.ChartTimeMs ?? 0d : _selectedMs;
        private bool CanMoveTimeline => (_seekStep is SeekStep.Playing or SeekStep.Paused or SeekStep.Ended) && DurationMs > 0d;
        private bool CanResumeTimeline => _seekStep == SeekStep.Paused;
        private bool IsTransferringReplay => _seekStep >= SeekStep.PrepareReplacement;
        private ReplayWatchView.Playback ControlState => _seekStep switch
        {
            SeekStep.Playing => ReplayWatchView.Playback.Playing,
            SeekStep.Paused => ReplayWatchView.Playback.Paused,
            SeekStep.Ended => ReplayWatchView.Playback.Ended,
            _ => ReplayWatchView.Playback.Seeking
        };

        internal static void OnApplicationFocus(bool focus)
        {
            if (!focus)
                _view?.SetInputAvailable(false);
        }

        internal static bool OwnsAudioOffset(IntPtr controller, IntPtr channel)
        {
            var watch = _current;
            return watch?._seekAudio != null &&
                (watch._seekStep != SeekStep.Playing || watch._driver?.UsesLocatedClock == true) &&
                watch._seekAudio.Owns(controller, channel);
        }

        internal static bool IsRestoringInput(IfceRef0010.IfceRef0026 judge) =>
            _current?._driver is { IsRestoring: true } driver && driver.Owns(judge);

        internal static void PrepareTrackFrame(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            var watch = _current;
            if (watch == null || !watch.OwnsReplayTrack(track) ||
                watch._seekStep == SeekStep.Playing)
                return;
            watch._previewTrackFrame = watch._previewBucketsFrame = -1;
            try
            {
                if ((watch._seekStep is SeekStep.Present or SeekStep.Schedule or SeekStep.Ended) ||
                    (watch._seekStep == SeekStep.Paused && !watch._previewRequested))
                {
                    watch._driver.RebaseDrawInput();
                    return;
                }
                if (!watch._previewRequested)
                    return;
                if (watch._seekPreview != null && !watch._seekPreview.Owns(track))
                {
                    watch._seekPreview.Dispose();
                    watch._seekPreview = null;
                    watch._previewOwnsOutput = false;
                    watch._failedPreviewMs = double.NaN;
                }
                bool failedTarget = watch._failedPreviewMs == watch._selectedMs;
                if (!failedTarget)
                    watch._seekPreview ??= new ReplaySeekPreview(track);
                if (watch._seekPreview?.Owns(track) != true)
                    return;
                watch._seekPreview.Select(watch._selectedMs);
                bool prepared = !failedTarget && watch._seekPreview.Prepare();
                if (!prepared && !failedTarget)
                {
                    watch._failedPreviewMs = watch._selectedMs;
                    ShowNotice("无法显示目标时刻，回放仍然暂停。");
                }
                if (prepared || watch._seekPreview.HasDisplayedFrame)
                {
                    if (!watch._previewOwnsOutput)
                        NegativeSpeedVisualRuntime.ReleaseReplayMirrors();
                    watch._previewTrackFrame = Time.frameCount;
                }
            }
            catch (Exception error)
            {
                watch._failedPreviewMs = watch._selectedMs;
                if (watch._seekPreview?.HasDisplayedFrame == true)
                    watch._previewTrackFrame = Time.frameCount;
                LogStartFailure("prepare replay preview", error);
                ShowNotice("无法显示目标时刻的音符，回放仍然暂停。");
            }
        }

        private bool OwnsReplayTrack(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            track != null && _driver != null && _scene != null && !_showingResults &&
            GameScene.IfceRef0034?.Pointer == _scene.Pointer &&
            _scene.track?.Pointer == track.Pointer;

        internal static void FilterReplayTrackBuckets(
            Il2CppSystem.Collections.Generic.Dictionary<IfceRef0008.IfceRef0030,
                Il2Cppifapp.Game.Common.UnorderedListVal<int>> lists)
        {
            PracticeRuntime.FilterPreviewBuckets(lists);
            var watch = _current;
            if (watch == null || watch._previewTrackFrame != Time.frameCount || lists == null)
                return;
            var track = Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
            if (!watch.OwnsReplayTrack(track) || !SuppressPreviewBuckets(track, lists))
                return;
            watch._previewBucketsFrame = Time.frameCount;
        }

        internal static bool SuppressPreviewBuckets(Il2Cppifapp.Game.Scenes.Game.Track track,
            Il2CppSystem.Collections.Generic.Dictionary<IfceRef0008.IfceRef0030,
                Il2Cppifapp.Game.Common.UnorderedListVal<int>> lists)
        {
            if (track == null || lists == null || track.IfceRef0333?.Pointer != lists.Pointer)
                return false;
            Span<IntPtr> buckets = stackalloc IntPtr[NativeLayoutCatalog.SideCount];
            int count = 0;
            for (int side = 0; side < NativeLayoutCatalog.SideCount; side++)
            {
                var key = (IfceRef0008.IfceRef0030)side;
                if (!lists.ContainsKey(key))
                    continue;
                var bucket = lists[key];
                if (bucket == null || bucket.Pointer == IntPtr.Zero)
                    return false;
                buckets[count++] = bucket.Pointer;
            }
            for (int i = 0; i < count; i++)
                Marshal.WriteInt32(buckets[i], NativeLayoutCatalog.Runtime.ListCount, 0);
            return true;
        }

        internal static void RetireLivePreviewActors(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            TimingNoInputSkyVisualRuntime.HideReplayOutput();
            VisualNoteRuntime.HideReplayOutput();
            Flick3DVisualRuntime.HideReplayOutput();
            SkynoteVisualRuntime.HideReplayOutput();
            SkynoteHitEffectRuntime.HideReplayOutput();
            TimingGroupVisualRuntime.HideReplayOutput();
            NegativeSpeedVisualRuntime.HideReplayOutput();
            NegativeFlickVisualRuntime.HideReplayOutput();
            BombSkinRuntime.HideReplayOutput();
            SkyBlockVisualRuntime.HideReplayOutput();
            SkyBlockLineGlowRuntime.HideReplayOutput(track);
        }

        internal static bool UsesPreviewOutput(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            _current is { } watch && watch._previewBucketsFrame == Time.frameCount &&
            watch.OwnsReplayTrack(track);

        internal static void PublishTrackFrame(Il2Cppifapp.Game.Scenes.Game.Track track, bool preview)
        {
            var watch = _current;
            if (watch == null || !watch.OwnsReplayTrack(track))
                return;
            if (preview)
            {
                if (!watch._previewOwnsOutput)
                {
                    RetireLivePreviewActors(track);
                    watch._previewOwnsOutput = true;
                }
                watch._seekPreview.Publish();
                return;
            }
            if (watch._previewOwnsOutput)
            {
                watch._seekPreview?.Hide();
                watch._previewOwnsOutput = false;
            }
            if (watch._seekStep == SeekStep.Present)
                watch._framePresented = true;
        }

        internal static bool PreparingPreview => _current?._previewTrackFrame == Time.frameCount;

        internal static ReplaySeekPreview PreviewForTrack(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            UsesPreviewOutput(track) && _current._seekPreview?.Owns(track) == true ? _current._seekPreview : null;

        internal static double? DisplayedPreviewTime()
        {
            var watch = _current;
            var track = watch?._scene?.track;
            return watch != null && watch._seekStep == SeekStep.Paused && watch.OwnsReplayTrack(track) &&
                watch._seekPreview?.Owns(track) == true && watch._seekPreview.HasDisplayedFrame
                ? watch._seekPreview.DisplayedMs : null;
        }

        private bool UpdateTimeline(ReplayWatchView.Controls controls)
        {
            if (_seekStep == SeekStep.Restore && _rateAudio?.Preparing == true && controls.Escape)
            {
                ReleaseRateAudio();
                _requestedRate = _appliedRate;
                _recoveringRate = _rateOnlyChange = false;
                _frozenMs = _selectedMs;
                _seekStep = SeekStep.Paused;
                _previewRequested = true;
                ShowNotice("已取消音频准备。");
                return true;
            }
            UpdateRateRequest(controls.Rate);
            if (_seekStep == SeekStep.Playing)
            {
                if (_seekAudio == null)
                    _seekAudio = ReplaySeekAudio.TryCapture(_replayChart != null);
                ObserveVideoPhase();
                if (_rateAudio != null && _seekAudio?.IsCurrent != true)
                    throw new InvalidOperationException("The replay rate audio owner changed.");
            }
            if (CanMoveTimeline && controls.ClearRange)
                _playbackRange = null;
            if (CanMoveTimeline && controls.ApplyRange is { } preset && preset.Fits(DurationMs))
            {
                if (_seekStep == SeekStep.Playing && !PauseTimeline()) return false;
                _playbackRange = preset.StartMs == 0 && preset.EndMs == DurationMs ? null : preset;
                _selectedMs = preset.StartMs;
                _seekStep = SeekStep.Paused;
                _previewRequested = true;
                _rangeCursorPreview = false;
                ShowNotice(null);
                return true;
            }
            if (CanMoveTimeline && controls.TogglePlayback && _seekStep != SeekStep.Playing &&
                controls.DraftRange is { } range && range.Fits(DurationMs))
            {
                PlaybackRange? requested = range.StartMs == 0 && range.EndMs == DurationMs ? null : range;
                if (requested != _playbackRange)
                {
                    _playbackRange = requested;
                    if (!_previewRequested || _rangeCursorPreview || !range.Contains(PositionMs))
                        _selectedMs = range.StartMs;
                    _seekStep = SeekStep.Paused;
                    _rangeCursorPreview = false;
                    SubmitRatePosition();
                    return true;
                }
                if (_rangeCursorPreview) _selectedMs = range.StartMs;
            }
            bool seek = controls.TimelineRatio.HasValue || controls.AbsoluteMs.HasValue;
            if (CanMoveTimeline && seek)
            {
                double target = controls.TimelineRatio is double ratio
                    ? Math.Clamp(ratio, 0d, 1d) * DurationMs
                    : Math.Clamp(controls.AbsoluteMs.Value, 0d, DurationMs);
                if ((controls.DraftRange ?? _playbackRange) is { } interval)
                    target = Math.Clamp(target, interval.StartMs, interval.EndMs);
                if (_seekStep == SeekStep.Playing && !PauseTimeline())
                    return false;
                if (_seekStep != SeekStep.Ended || target < DurationMs)
                {
                    if (_seekStep == SeekStep.Ended && _notice == ReplayEndedNotice)
                        ShowNotice(null);
                    _seekStep = SeekStep.Paused;
                    _selectedMs = target;
                    _rangeCursorPreview = controls.RangeDrag;
                    _previewRequested = true;
                }
            }
            if (controls.TogglePlayback && !controls.DragInProgress && !seek)
            {
                if (_seekStep == SeekStep.Playing)
                    return PauseTimeline();
                if (CanResumeTimeline)
                {
                    _rangeCursorPreview = false;
                    if (_playbackRange is { } interval && _selectedMs >= interval.EndMs)
                        _selectedMs = interval.StartMs;
                    SubmitRatePosition();
                }
            }
            if (!seek && !controls.DragInProgress && _seekStep == SeekStep.Playing && StartRateChange())
                return true;
            if (_seekStep == SeekStep.Ended)
                return true;
            if (_seekStep != SeekStep.Playing)
            {
                AdvanceSeek();
                return true;
            }
            return false;
        }

        private bool PauseTimeline()
        {
            _frozenMs = _driver.ChartTimeMs;
            _seekStep = SeekStep.Paused;
            _seekDeadline = Time.realtimeSinceStartupAsDouble + 5d;
            _selectedMs = _frozenMs;
            _previewRequested = false;
            _pausePending = true;
            try
            {
                _driver.FreezeDrawInput();
                ReleaseRateAudio();
                BackgroundSkin.CurrentReplayVideo?.PauseForReplay();
                ConfirmTimelinePause();
            }
            catch (Exception error)
            {
                LogStartFailure("pause replay for positioning", error);
                RequireReplacementAudio();
            }
            return true;
        }

        private void PauseAtPlaybackBoundary()
        {
            PauseTimeline();
            if (!_replaceAudioOnResume)
                ShowNotice("已到区间终点。");
        }

        private void ConfirmTimelinePause()
        {
            _seekAudio ??= ReplaySeekAudio.TryCapture(_replayChart != null);
            var result = _seekAudio?.Pause(_frozenMs) ?? ReplaySeekAudio.PauseResult.Pending;
            if (result == ReplaySeekAudio.PauseResult.Pending &&
                Time.realtimeSinceStartupAsDouble < _seekDeadline)
                return;
            _pausePending = false;
            _seekDeadline = 0d;
            if (result is ReplaySeekAudio.PauseResult.Lost or ReplaySeekAudio.PauseResult.Pending)
            {
                ChartExtMod.Log.Warning($"[Replay] Cannot pause chart at {_frozenMs:F0} ms. Audio status: {result}.");
                RequireReplacementAudio();
            }
        }

        private void RequireReplacementAudio()
        {
            _pausePending = false;
            _seekDeadline = 0d;
            _replaceAudioOnResume = true;
            ShowNotice("回放音轨已失效，继续播放时将从所选位置重新载入。");
        }

        private void SubmitTimelinePosition()
        {
            if (_pausePending)
            {
                _resumeAfterPause = true;
                return;
            }
            _resumeAfterPause = false;
            if (_driver.HasCompleted && _selectedMs == DurationMs)
            {
                HoldPlaybackAtEnd(audioAlreadyPaused: true);
                return;
            }
            BeginRatePosition();
            _seekLimit = _selectedMs == _frozenMs && _selectedMs < DurationMs
                ? _driver.ConsumedEvents : _timeline.EventLimit(_selectedMs);
            if (_videoBeforeStart)
            {
                _seekVideo?.ClearReplaySeek(play: false);
                _seekVideo = null;
            }
            _framePresented = _restored = _videoQueued = _videoBeforeStart = false;
            _seekDeadline = Time.realtimeSinceStartupAsDouble + 45d;
            if (_replaceAudioOnResume || _seekLimit < _driver.ConsumedEvents || _selectedMs < _frozenMs)
            {
                _seekStep = SeekStep.PrepareReplacement;
                _replacementPayload = OwnedCustomSceneFlow.CopyPayload(GameScene.IfceRef0088);
                if (!MatchesPayload(_replacementPayload))
                    throw new InvalidOperationException("The replay target changed before seeking.");
                if (_replayChart != null)
                {
                    if (!CustomSongRuntime.TryGetValidatedChart(_replayChart, out var activeBlueprint) ||
                        !ReferenceEquals(activeBlueprint, _replayBlueprint))
                        throw new InvalidOperationException("The installed replay chart generation changed.");
                    _replacement = CustomChartLaunchRequest.Instantiate(_scene, _replayChart, _replayBlueprint,
                        anomalyEnabled: false, deferNativeModel: true);
                }
                return;
            }
            _seekStep = SeekStep.Restore;
            _seekAudio.Prepare(_selectedMs);
        }

        private void AdvanceSeek()
        {
            try
            {
                double now = Time.realtimeSinceStartupAsDouble;
                if (_seekStep == SeekStep.Paused)
                {
                    if (_pausePending)
                    {
                        try { ConfirmTimelinePause(); }
                        catch (Exception error)
                        {
                            LogStartFailure("confirm replay music pause", error);
                            RequireReplacementAudio();
                        }
                    }
                    if (!_pausePending && _resumeAfterPause) SubmitTimelinePosition();
                    return;
                }
                if (_seekStep is SeekStep.Playing or SeekStep.Ended)
                    return;
                if (now >= _seekDeadline)
                    throw new TimeoutException($"The replay seek timed out during {_seekStep}.");

                switch (_seekStep)
                {
                    case SeekStep.PrepareReplacement:
                        if (_replacement != null && !_replacement.AdvanceReplayModel()) return;
                        StartReplaySceneTransfer();
                        return;
                    case SeekStep.Unload:
                        if (!_seekUnload.Advance() || _oldReplayScene.isLoaded || GameScene.IfceRef0034 != null)
                            return;
                        _seekPreview?.Dispose();
                        _seekPreview = null;
                        _scene = null;
                        _driver = null;
                        _seekAudio = null;
                        GameScene.IfceRef0088 = _replacementPayload;
                        _seekLoad = new OwnedCustomLibrarySceneLoad("GameScene");
                        _seekStep = SeekStep.Load;
                        return;
                    case SeekStep.Load:
                        if (!_seekLoad.Advance()) return;
                        _seekStep = SeekStep.Bind;
                        return;
                    case SeekStep.Bind:
                        BindReplacementReplayScene();
                        return;
                    case SeekStep.Restore:
                        if (_seekAudio == null)
                        {
                            _seekAudio = ReplaySeekAudio.TryCapture(_replayChart != null);
                            if (_seekAudio == null) return;
                            _seekAudio.Prepare(_selectedMs);
                        }
                        if (!_restored)
                            _restored = _driver.RestoreThrough(_seekLimit, _selectedMs);
                        if (_exitRequested && _restored)
                        {
                            FinishPlayback(true, null);
                            return;
                        }
                        if (!_restored || !PrepareRateAudio() || !PrepareReplayVideo())
                            return;
                        if ((int)GameScene.IfceRef0275() == 1)
                            _scene.IfceRef0320 = (GameScene.IfceRef0321)3;
                        if (_exitRequested)
                        {
                            FinishPlayback(true, null);
                            return;
                        }
                        _seekStep = SeekStep.Present;
                        return;
                    case SeekStep.Present:
                        if (!_framePresented) return;
                        if (_selectedMs >= DurationMs)
                        {
                            HoldPlaybackAtEnd(audioAlreadyPaused: true);
                            return;
                        }
                        ScheduleRatePosition();
                        _seekStep = SeekStep.Schedule;
                        return;
                    case SeekStep.Schedule:
                        if (!AcceptRatePosition()) return;
                        _seekStep = SeekStep.Playing;
                        if (!_videoBeforeStart)
                        {
                            _seekVideo?.ClearReplaySeek(play: true);
                            _seekVideo = null;
                        }
                        return;
                }
            }
            catch (Exception error)
            {
                if (!RetainAfterAudioLoss(error) && !TryRecoverRate(error)) FailSeek(error);
            }
        }

        private bool RetainAfterAudioLoss(Exception error)
        {
            if (error is not ReplaySeekAudio.ChannelLostException || !OwnsActiveGame ||
                _exitRequested || (int)GameScene.IfceRef0275() != 3)
                return false;
            LogStartFailure("replay audio lost during positioning", error);
            ReleaseRateAudio();
            _seekVideo?.ClearReplaySeek(play: false);
            _seekVideo = null;
            _videoBeforeStart = false;
            _seekStep = SeekStep.Paused;
            _previewRequested = false;
            _resumeAfterPause = false;
            _frozenMs = _driver.ChartTimeMs;
            RequireReplacementAudio();
            return true;
        }

        private void StartReplaySceneTransfer()
        {
            _view?.CancelSpeedMenu();
            ReleaseRateAudio();
            _ratedVideo?.ResetReplayRate();
            _ratedVideo = null;
            _oldReplayScene = _scene.gameObject.scene;
            _seekUnload = new OwnedCustomLibrarySceneUnload("GameScene", _oldReplayScene.IdentityKey());
            if (_input?.IsCurrent != true)
                throw new InvalidOperationException("The replay input receiver changed before seeking.");
            ReleaseInput();
            _input = ReplayInputLease.TakeForSceneTransfer();
            if (_input == null)
                throw new InvalidOperationException("Could not retain replay controls during scene replacement.");
            _replacement?.Submit(_replayBlueprint.LibraryGeneration);
            _seekStep = SeekStep.Unload;
        }

        private void BindReplacementReplayScene()
        {
            var scene = _seekLoad.Result.Scene;
            var active = GameScene.IfceRef0034;
            if (active == null || active.gameObject.scene.IdentityKey() != scene.IdentityKey() ||
                GameScene.IfceRef0224 == null || (int)GameScene.IfceRef0275() != 1)
                return;
            if (!MatchesPayload(GameScene.IfceRef0088) || active.track == null)
                throw new InvalidOperationException("The replacement replay scene belongs to another target.");
            TrackLoadedScene(active);
            if (_replayOfficial != null)
            {
                active.IfceRef0128(_replayOfficial.Key, IfceRef0065.IfceRef0318(_replayOfficial.Key));
                BindScene(active);
            }
            else
            {
                CustomSongRuntime.Select(_replayChart);
                _replacement.Install(_replayBlueprint.LibraryGeneration);
                string key = _replayChart.Song.BaseName + _replayChart.Slot + ".spc";
                using (SongTitleFontFallback.PrepareGameplayTitle(active, _song.Id))
                    _replacement.LoadModel(key, () => active.IfceRef0128(key, _replacement.Model));
                SkynoteRuntime.RequireReady();
                FreeGround.RequireReady();
                BindScene(active);
                DifficultyPageAppearance.ApplyGameplay(active, _replayChart);
                _replacement.Complete();
                _replacement = null;
            }
            _seekLoad = null;
            _seekUnload = null;
            _replacementPayload = null;
            _replaceAudioOnResume = false;
            _seekStep = SeekStep.Restore;
        }

        private void ObserveVideoPhase()
        {
            if (_videoBeforeStart && _seekVideo != null &&
                _driver.ChartTimeMs >= _videoChartMs - _videoSourceSeconds * 1000d)
            {
                _seekVideo.ClearReplaySeek(play: true);
                _seekVideo = null;
                _videoBeforeStart = false;
            }
            if (_videoPath == null && BackgroundSkin.CurrentReplayVideo is { } video &&
                video.TryReadReplayPhase(out double sourceTime, out double duration))
            {
                _videoPath = video.SourcePath;
                _videoChartMs = _driver.ChartTimeMs;
                _videoSourceSeconds = sourceTime;
                _videoLength = duration;
            }
        }

        private bool PrepareReplayVideo()
        {
            if (_videoPath == null && _expectedRateVideo != null)
            {
                var expected = BackgroundSkin.CurrentReplayVideo;
                if (expected == null || !expected.TryReadReplayPhase(out double time, out double duration))
                    return false;
                if (!string.Equals(expected.SourcePath, _expectedRateVideo, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("The replay background does not match the requested video.");
                _videoPath = expected.SourcePath;
                _videoChartMs = _selectedMs;
                _videoSourceSeconds = time;
                _videoLength = duration;
            }
            if (_videoPath == null)
                return true;
            var video = BackgroundSkin.CurrentReplayVideo;
            if (video == null)
                return false;
            if (!string.Equals(video.SourcePath, _videoPath, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The replay background source changed while seeking.");
            if (!_videoQueued)
            {
                double source = _videoSourceSeconds + (_selectedMs - _videoChartMs) / 1000d;
                _videoBeforeStart = source < 0d;
                if (!video.QueueReplaySeek(Math.Max(0d, source) % _videoLength))
                    return false;
                _seekVideo = video;
                _videoQueued = true;
            }
            return _seekVideo.ReplayFrameReady;
        }

        private void ExitFromControls()
        {
            if (_seekStep is SeekStep.Unload or SeekStep.Load or SeekStep.Bind ||
                ((int)GameScene.IfceRef0275() == 1 && _seekStep == SeekStep.Restore))
            {
                _exitRequested = true;
                return;
            }
            FinishPlayback(_driver?.HasCompleted != true, null);
        }

        private void HoldPlaybackAtEnd(bool audioAlreadyPaused = false)
        {
            double end = DurationMs;
            _driver.HoldAtEnd(end);
            _seekStep = SeekStep.Ended;
            _frozenMs = _selectedMs = end;
            _seekDeadline = 0d;
            _previewRequested = false;
            try
            {
                if (_rateAudio != null) ReleaseRateAudio();
                else if (!audioAlreadyPaused && _seekAudio?.Pause(end) == ReplaySeekAudio.PauseResult.Lost)
                {
                    _replaceAudioOnResume = true;
                    ChartExtMod.Log.Warning($"[Replay] Audio handle was lost at the replay end ({end:F0} ms).");
                }
            }
            catch (Exception error) { LogStartFailure("pause music at replay end", error); }
            try
            {
                _seekVideo?.ClearReplaySeek(play: false);
                _seekVideo = null;
                BackgroundSkin.CurrentReplayVideo?.PauseForReplay();
            }
            catch (Exception error) { LogStartFailure("pause background at replay end", error); }
            ShowNotice(ReplayEndedNotice);
        }

        private void FailSeek(Exception error)
        {
            LogStartFailure("position replay", error);
            bool oldSceneStillUsable = _seekStep == SeekStep.PrepareReplacement && OwnsActiveGame;
            if (oldSceneStillUsable)
            {
                RetireReplacement();
                _seekUnload = null;
                _seekStep = SeekStep.Paused;
                EnsureInput();
                ShowNotice("回放定位准备失败，已保留当前回放。");
                return;
            }
            ShowNotice("回放定位失败，已结束本次回放。");
            if (_scene == null || (int)GameScene.IfceRef0275() != 3)
            {
                _retiredLoad = _seekLoad?.Phase is CustomSceneOperationPhase.Pending or
                    CustomSceneOperationPhase.Succeeded ? _seekLoad : null;
                _retiredUnload = _seekUnload?.Phase == CustomSceneOperationPhase.Pending
                    ? _seekUnload : null;
                _seekLoad = null;
                _seekUnload = null;
                _noticeUntil = double.PositiveInfinity;
                ShowTerminalSeekError();
                EndWatch();
                return;
            }
            FinishPlayback(true, "回放定位失败，详见扩展日志。");
        }

        private static void AdvanceRetiredSeek()
        {
            if (_retiredLoad == null && _retiredUnload == null)
                return;
            try
            {
                if (_retiredLoad != null && _retiredLoad.Advance())
                {
                    var scene = _retiredLoad.Result.Scene;
                    _retiredLoad = null;
                    if (scene.isLoaded)
                        _retiredUnload = new OwnedCustomLibrarySceneUnload("GameScene", scene.IdentityKey());
                }
                if (_retiredUnload?.Advance() == true)
                    _retiredUnload = null;
            }
            catch (Exception error)
            {
                LogStartFailure("retire abandoned replay scene transfer", error);
                _retiredLoad = null;
                _retiredUnload = null;
            }
        }

        private static void ShowTerminalSeekError() =>
            _notice = "无法完成回放定位，详见扩展日志。若界面没有恢复，请重新打开游戏。";

        private void RetireReplacement()
        {
            if (_replacement == null)
                return;
            bool submitted = _replacement.HasNativeOwnership;
            _replacement.Fail();
            if (submitted) _replacement.Complete();
            _replacement = null;
            _replacementPayload = null;
        }

        private void RetireSeek()
        {
            ReleaseRateAudio();
            _playbackRange = null;
            _rateCache.Current = null;
            _ratedVideo?.ResetReplayRate();
            _ratedVideo = null;
            _view?.CancelSpeedMenu();
            _seekPreview?.Dispose();
            _seekPreview = null;
            _seekVideo?.ClearReplaySeek(play: false);
            _seekVideo = null;
            RetireReplacement();
            _previewTrackFrame = _previewBucketsFrame = -1;
            _previewOwnsOutput = false;
            _previewRequested = false;
            _pausePending = _resumeAfterPause = _replaceAudioOnResume = false;
            _failedPreviewMs = double.NaN;
            _seekStep = SeekStep.Playing;
        }
    }
}
