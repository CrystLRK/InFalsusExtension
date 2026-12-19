using System;
using UnityEngine;
using Keyboard = UnityEngine.InputSystem.Keyboard;
#if MELONLOADER
using IfceRef0008;
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.NativeTime;
#elif BEPINEX
using IfceRef0009;
using ifapp.Game;
using ifapp.Game.Input;
using ifapp.Game.Scenes;
using ifapp.NativeTime;
#endif

namespace InFalsusChartExt
{
    /// <summary>Keeps a single practice menu and coordinates its succession of native attempts.</summary>
    internal sealed class PracticeNativeVisit : IDisposable
    {
        private enum Phase { Loading, Menu, InitialStart, PausePending, NativeResume, Scheduling, Playing, Ended, Returning, Closed }

        private readonly PracticeNativeTarget _target;
        private readonly IfceRef0064 _payload;
        private readonly ReplayWatchView _view;
        private SongSelectScene _selection;
        private PracticeSelectionLease _selectionInput;
        private GameScene _pausedSource;
        private ReplayInputLease _pausedSourceInput;
        private PracticeNativeLoad _load;
        private GameScene _scene;
        private PracticeNativeInput _gameInput;
        private ReplayInputLease _menuInput;
        private PracticeNativeAudio _audio;
        private readonly ReplayRateAudio.Cache _rateCache = new();
        private long _preparedFrames;
        private PracticeNativeFrame _frame;
        private ReplaySeekPreview _preview;
        private bool _draggingPreview;
        private int _previewPreparedFrame = -1;
        private int _previewBucketFrame = -1;
        private bool _previewIsVisible;
        private VideoBackgroundRuntime _pausedVideo;
        private VideoBackgroundRuntime _positionedVideo;
        private string _videoPath;
        private bool _videoRequested;
        private Phase _phase;
        private bool _loadSubmitted, _normal, _adjusted, _started, _positionChanged;
        private bool _audioScheduled;
        private bool _nativeResumeRequested;
        private bool _videoStarted;
        private double _duration, _position, _deadline;
        private double _audioEntryMs, _leadInMs, _pauseMs, _attemptEndMs;
        private string _notice;
        private decimal _rate = 1m;
        private PlaybackRange? _range;
        private decimal _draftRate = 1m;
        private bool _startFullOnLoad;
        private bool CanContinue => _phase == Phase.Menu && _started && !_frame.Ended && OwnsScene();
        private ReplaySeekPreview.Geometry _fullPreviewGeometry;
        private double _failedPreviewMs = double.NaN;
        private Exception _failure;
        private bool _failed;
        private bool _autoplay, _loop, _endingLoop;
        private bool? _nativeMirror;
        private bool _draftMirror, _activeMirror;
        private readonly ReplaySeekPreview.Geometry[] _directions = new ReplaySeekPreview.Geometry[2];
        private PracticeNativeLoad _afterGeometry;
        private readonly record struct AttemptSettings(decimal Rate, bool Auto, bool Scroll, bool Mirror);
        private AttemptSettings Draft => new(_draftRate, _autoplay, OptionsOverlay.PracticeKeepScrollSpeed, _draftMirror);
        private AttemptSettings Current => new(_rate, _activeAutoplay, _keepScroll, _activeMirror);
        private bool _activeAutoplay, _keepScroll;
        private Il2Cppifapp.Game.Scenes.Game.Track _scaledTrack;
        private double _originalDepth, _appliedDepth;
        private PracticeScrollVisual _scroll;

        internal PracticeScrollVisual ScrollFor(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            _scroll != null && !_failed && _scroll.Matches(track) && _scene != null &&
            _scene.track?.Pointer == track.Pointer && _phase != Phase.Closed ? _scroll : null;

        internal void PresentScroll(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            var visual = ScrollFor(track);
            if (visual != null && _frame?.OwnsAttempt == true && OwnsTrack(track))
                visual.Present(track, _phase == Phase.Playing);
        }

        private void BindScroll()
        {
            if (!_keepScroll || _rate == 1m) return;
            var track = _scene.track;
            if (!OwnsTrack(track) || !_frame.OwnsAttempt)
                throw new InvalidOperationException("Practice track ownership changed.");
            double original = track.IfceRef0319;
            double adjusted = original / (double)_rate;
            if (!double.IsFinite(adjusted) || adjusted <= 0d)
                throw new InvalidOperationException("Practice track depth is invalid.");
            _originalDepth = original;
            _appliedDepth = adjusted;
            _scaledTrack = track;
            track.IfceRef0319 = adjusted;
            if (track.IfceRef0319 != adjusted)
                throw new InvalidOperationException("Cannot set the practice scroll speed.");
            _scroll = new PracticeScrollVisual(track, original, _rate);
        }

        private void ReleaseScroll()
        {
            _scroll?.Dispose();
            _scroll = null;
            var track = _scaledTrack;
            _scaledTrack = null;
            if (track != null && OwnsTrack(track) && _frame?.OwnsAttempt == true &&
                track.IfceRef0319 == _appliedDepth)
                track.IfceRef0319 = _originalDepth;
        }

        internal PracticeNativeVisit(SongSelectScene source, IfceRef0064 payload, PracticeNativeTarget target)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _payload = OwnedCustomSceneFlow.CopyPayload(payload);
            try
            {
                _selection = source;
                _selectionInput = PracticeSelectionLease.Take(source) ??
                    throw new InvalidOperationException("The practice selector lost input ownership.");
                _load = new PracticeNativeLoad(target, _payload, null, normal: false);
                _view = new ReplayWatchView(practice: true);
                _phase = Phase.Loading;
                SetDeadline();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal PracticeNativeVisit(GameScene source, IfceRef0064 payload, PracticeNativeTarget target)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            try
            {
                _payload = OwnedCustomSceneFlow.CopyPayload(payload);
                _pausedSourceInput = ReplayInputLease.TakeForPracticePause(source) ??
                    throw new InvalidOperationException("The native pause menu lost input ownership.");
                _pausedSource = source;
                _duration = LogicalNotePlayer.IfceRef0028.IfceRef0225;
                var judge = GameScene.IfceRef0224;
                var worker = source.IfceRef0136;
                double pausedMs = IfceRef0010.IfceRef0026.IfceRef0290(worker, GameScene.IfceRef0275(), judge.IfceRef0291 / 1000d, judge.IfceRef0271) * 1000d;
                if (!double.IsFinite(pausedMs) || !double.IsFinite(_duration) || _duration <= 0d)
                    throw new InvalidOperationException("The paused chart time is unavailable.");
                _position = Math.Clamp(pausedMs, 0d, Math.BitDecrement(_duration));
                _positionChanged = true;
                _load = new PracticeNativeLoad(target, _payload, null, normal: false);
                _view = new ReplayWatchView(practice: true);
                _phase = Phase.Loading;
                SetDeadline();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal bool Tick()
        {
            try
            {
                if (_phase == Phase.Closed)
                    return false;
                if (_failed)
                {
#if LAYER_CANVAS
                    if (_load?.IsPending == true || CoreScene.IfceRef0404)
#else
                    if (_load?.IsPending == true || CoreScene.IfceRef0184)
#endif
                        return true;
                    if (_phase != Phase.Returning)
                    {
                        _scene = _load?.Scene ?? _scene;
                        Exit();
                    }
                    else if (!OwnsScene() || Time.realtimeSinceStartupAsDouble >= _deadline)
                        _phase = Phase.Closed;
                    return _phase != Phase.Closed;
                }
                if (_failure != null)
                    throw new InvalidOperationException("Practice input failed.", _failure);
                if (_phase == Phase.Loading)
                    AdvanceLoad();
                else if (_phase == Phase.Returning)
                {
#if LAYER_CANVAS
                    if (!OwnsScene() && !CoreScene.IfceRef0404)
#else
                    if (!OwnsScene() && !CoreScene.IfceRef0184)
#endif
                        _phase = Phase.Closed;
                    else
                        RequireTime("leave practice");
                }
                else if (!OwnsScene())
                    _phase = Phase.Closed;
                else
                    AdvanceGame();
                return _phase != Phase.Closed;
            }
            finally { RefreshView(); }
        }

        internal void ReadTextEvent() => _view.ReadSpeedTextEvent();

        internal bool OwnsGameplay => OwnsScene() && !_scene.enabled && _phase != Phase.Closed;
        internal PracticeRateMetrics TrackMetrics(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            _phase == Phase.Playing && _audio?.Metrics is { } metrics && track != null &&
            _scene != null && _scene.track?.Pointer == track.Pointer ? metrics : null;

        internal PlaybackRange? LineRange(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            if (_range is not { } range || (range.StartMs == 0d && range.EndMs == _duration) ||
                _phase is Phase.Loading or Phase.Closed or Phase.Returning ||
                !OwnsTrack(track) || _frame?.OwnsAttempt != true)
                return null;
            return range;
        }

        internal bool OwnsScoreDisplay(GameScene scene) =>
            _phase == Phase.Playing && !_failed && scene == _scene && _frame?.OwnsAttempt == true;

        internal bool AutoplayActive => OwnsGameplay && _phase == Phase.Playing && _activeAutoplay;
        internal bool AllowsTailGuard => !OwnsGameplay || !_adjusted && _phase is Phase.InitialStart or Phase.Playing;
        internal void FailAutoplay(Exception failure) => _failure ??= failure;

        internal void FailAndReturn()
        {
            if (_failed)
            {
                _phase = Phase.Closed;
                return;
            }
            _failed = true;
            _load?.Dispose();
            _gameInput?.Allow(false);
        }

        internal void FocusLost()
        {
            _loop = false;
            _view.SetInputAvailable(false);
            if (_phase == Phase.Playing)
                Pause();
        }

        internal bool OwnsAudioOffset(IntPtr controller, IntPtr channel) => OwnsScene() &&
            _audio?.Owns(controller, channel, _adjusted) == true;

        private bool OwnsTrack(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            track != null && OwnsScene() && _scene.track?.Pointer == track.Pointer;

        internal void PreparePreviewFrame(Il2Cppifapp.Game.Scenes.Game.Track track)
        {
            if (!_positionChanged || _phase is not (Phase.Menu or Phase.PausePending or Phase.Ended) ||
                !OwnsTrack(track) || _failed)
                return;
            _previewPreparedFrame = _previewBucketFrame = -1;
            try
            {
                if (_failedPreviewMs != _position)
                {
                    if (_preview != null && !_preview.Owns(track))
                    {
                        _preview.Dispose();
                        _preview = null;
                        _previewIsVisible = false;
                    }
                    _preview ??= new ReplaySeekPreview(track, _fullPreviewGeometry, incremental: true);
                    _preview.SetDragging(_draggingPreview);
                    _preview.Select(_position);
                    if (_preview.Prepare())
                    {
                        if (!_previewIsVisible)
                            NegativeSpeedVisualRuntime.ReleaseReplayMirrors();
                        _previewPreparedFrame = Time.frameCount;
                        return;
                    }
                }
            }
            catch (Exception error)
            {
                ChartExtMod.Log.Warning("[Practice] preview: " + error.Message);
            }
            _failedPreviewMs = _position;
            _notice = "无法显示目标时刻，练习仍然暂停。";
            if (_preview?.Owns(track) == true && _preview.HasDisplayedFrame)
                _previewPreparedFrame = Time.frameCount;
        }

        internal void FilterPreviewBuckets(Il2CppSystem.Collections.Generic.Dictionary<IfceRef0008.IfceRef0030,
            Il2Cppifapp.Game.Common.UnorderedListVal<int>> lists)
        {
            var track = _scene?.track;
            if (_previewPreparedFrame == Time.frameCount && OwnsTrack(track) &&
                ReplayNativeWatch.SuppressPreviewBuckets(track, lists))
                _previewBucketFrame = Time.frameCount;
        }

        internal bool UsesPreviewOutput(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            _previewBucketFrame == Time.frameCount && OwnsTrack(track);

        internal void PublishPreviewFrame(Il2Cppifapp.Game.Scenes.Game.Track track, bool preview)
        {
            if (_preview == null || !OwnsTrack(track))
                return;
            if (preview && UsesPreviewOutput(track))
            {
                if (!_previewIsVisible)
                    ReplayNativeWatch.RetireLivePreviewActors(track);
                _previewIsVisible = true;
                try { _preview.Publish(); }
                catch (Exception error)
                {
                    _failedPreviewMs = _position;
                    _notice = "无法显示目标时刻，练习仍然暂停。";
                    ChartExtMod.Log.Warning("[Practice] preview publish: " + error.Message);
                }
            }
            else if (_previewIsVisible)
            {
                _preview.Hide();
                _previewIsVisible = false;
            }
        }

        internal bool PreparingPreview => _previewPreparedFrame == Time.frameCount;

        internal ReplaySeekPreview PreviewForTrack(Il2Cppifapp.Game.Scenes.Game.Track track) =>
            UsesPreviewOutput(track) && _preview?.Owns(track) == true ? _preview : null;

        internal double? DisplayedPreviewTime()
        {
            var track = _scene?.track;
            return _phase is Phase.Menu or Phase.PausePending or Phase.Ended && OwnsTrack(track) &&
                _preview?.Owns(track) == true && _preview.HasDisplayedFrame ? _preview.DisplayedMs : null;
        }

        private void AdvanceLoad()
        {
            RequireTime("load practice");
            if (_load.Failure != null && !_load.IsPending)
                throw new InvalidOperationException("Cannot load the selected practice chart.", _load.Failure);
            if (!_loadSubmitted)
            {
#if LAYER_CANVAS
                if (CoreScene.IfceRef0404 || !_load.Prepare())
#else
                if (CoreScene.IfceRef0184 || !_load.Prepare())
#endif
                    return;
                if (_selection != null)
                {
                    if (_selectionInput?.IsCurrent != true)
                        throw new InvalidOperationException("Practice song selection changed while preparing.");
                    _selectionInput.Dispose();
                    _selectionInput = null;
                    _load.Start(_selection);
                    _selection = null;
                }
                else if (_pausedSource != null)
                {
                    if (!Application.isFocused || _pausedSourceInput?.IsCurrent != true ||
                        !PracticeRuntime.ReadyPause(_pausedSource))
                        throw new InvalidOperationException("The normal pause menu is no longer current.");
                    _load.Restart(_pausedSource, fromNativePause: true);
                    ReplayPlayerCapture.Stop();
                    ReleasePausedSource();
                }
                else
                    _load.Restart(_scene);
                _loadSubmitted = true;
            }
            if (!_load.IsReady)
                return;
            _scene = _load.Scene;
            if (!_normal && !_nativeMirror.HasValue && _load.InstalledMirror is bool original)
            {
                _nativeMirror = original;
                _activeMirror = _draftMirror = original;
            }
            _load.Dispose();
            _load = null;
            if (_normal)
            {
                _phase = Phase.Closed;
                return;
            }
            if (_afterGeometry != null)
            {
                using var capture = new ReplaySeekPreview(_scene.track);
                _fullPreviewGeometry = _directions[_activeMirror ? 1 : 0] = capture.CaptureGeometry();
                _load = _afterGeometry;
                _afterGeometry = null;
                _loadSubmitted = false;
                SetDeadline();
                return;
            }
            _frame = new PracticeNativeFrame(_scene);
            _gameInput = PracticeNativeInput.Take(_scene, _frame, ReadInputClock, error => _failure = error);
            _audio = new PracticeNativeAudio(_target.Audio, _target.RetainAudioSource, _target.IsCustom, _rateCache);
            if (_duration == 0d)
                _duration = LogicalNotePlayer.IfceRef0028.IfceRef0225;
            if (!double.IsFinite(_duration) || _duration <= 0d)
                throw new InvalidOperationException("The practice chart has no usable duration.");
            _started = false;
            _videoPath = BackgroundSkin.FindBackgroundFile(_target.Key);
            if (_videoPath?.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) != true)
                _videoPath = null;
            if (_adjusted)
            {
                InputManager.CursorLockMode = InputManager.CursorMode.Locked;
                _frame.MarkAdjusted();
                BindScroll();
                _phase = Phase.Scheduling;
            }
            else
            {
                InputManager.CursorLockMode = InputManager.CursorMode.None;
                _phase = Phase.Menu;
                if (_startFullOnLoad)
                {
                    _startFullOnLoad = false;
                    StartOrResumeAttempt();
                }
            }
        }

        private void AdvanceGame()
        {
            if (!_adjusted)
            {
                double duration = LogicalNotePlayer.IfceRef0028.IfceRef0225;
                if (double.IsFinite(duration) && duration > _duration)
                    _duration = duration;
            }
            bool menu = _phase is Phase.Menu or Phase.Ended;
            if (menu && _pausedVideo == null && BackgroundSkin.CurrentReplayVideo is { } ready &&
                ready.TryReadReplayPhase(out _, out _))
            {
                _pausedVideo = ready;
                ready.PauseForReplay();
            }
            if (menu && _menuInput == null)
                _menuInput = ReplayInputLease.TakeForWatch(_scene);
            bool acceptsControls = Application.isFocused && (menu && _menuInput?.IsCurrent == true || _phase == Phase.Playing);
            bool editing = _view.CapturesEscape;
            var controls = _view.ReadControls(acceptsControls, keyboardPlayback: _phase != Phase.Playing);
            _draggingPreview = menu && acceptsControls && controls.DragInProgress;
            _preview?.SetDragging(_draggingPreview);
            bool escape = acceptsControls && (!editing || _phase == Phase.Playing) &&
                (controls.Escape || Keyboard.current?.escapeKey.wasPressedThisFrame == true);
            if (controls.Exit || escape && menu)
            {
                Exit();
                return;
            }
            if (controls.NormalPlay && menu)
            {
                ReturnToNormalPlay();
                return;
            }
            if (menu && controls.ToggleLoop)
            {
                _loop = !_loop;
                return;
            }
            if (menu && controls.ToggleMirror)
            {
                if (!_nativeMirror.HasValue) _notice = "未识别本局镜像设置，已保留原版方向。";
                else _draftMirror = !_draftMirror;
                return;
            }
            if (controls.TogglePracticeScroll && menu)
            {
                OptionsOverlay.TogglePracticeScroll();
                return;
            }
            if (controls.ToggleAutoplay && menu)
            {
                _autoplay = !_autoplay;
                return;
            }
            if (menu && controls.ContinueOriginal && CanContinue)
            {
                StartOrResumeAttempt();
                return;
            }
            // Changes in the menu belong to the next attempt, never the paused session.
            if (menu && controls.ApplyRange is { } preset && preset.Fits(_duration))
            {
                if (controls.Rate is >= .2m) _draftRate = controls.Rate.Value;
                _position = preset.StartMs;
                _positionChanged = true;
                _failedPreviewMs = double.NaN;
                _notice = null;
                return;
            }
            if (menu && controls.ClearRange)
            {
                _notice = null;
                return;
            }
            if (menu && controls.Rate is >= .2m)
            {
                _draftRate = controls.Rate.Value;
                return;
            }
            if (menu && (controls.TimelineRatio.HasValue || controls.AbsoluteMs.HasValue))
            {
                double requested = controls.TimelineRatio is double ratio ? ratio * _duration : controls.AbsoluteMs.Value;
                _position = Math.Clamp(requested, 0d, _duration);
                _positionChanged = true;
                _failedPreviewMs = double.NaN;
                _notice = null;
                return;
            }
            if (_phase == Phase.Playing && escape)
            {
                Pause();
                return;
            }
            if (menu && controls.TogglePlayback && !controls.DragInProgress)
            {
                StartFromA(controls.DraftRange ?? new PlaybackRange(0d, _duration));
                return;
            }

            if (_phase == Phase.InitialStart)
            {
                RequireTime("start native practice");
                if ((int)GameScene.IfceRef0275() != 3 || GameScene.IfceRef0288()?.IfceRef0289() != true)
                    return;
                _view.CollapsePracticeTimeline();
                _phase = Phase.Playing;
            }
            else if (_phase == Phase.PausePending)
            {
                RequireTime("pause practice audio");
                if (_endingLoop)
                {
                    if (_audio.TryPause(_pauseMs)) RestartLoop();
                    return;
                }
                if (_adjusted ? _audio.TryPause(_pauseMs) : _audio.TryPauseNative(_pauseMs))
                    _phase = Phase.Menu;
            }
            else if (_phase == Phase.NativeResume)
            {
                RequireTime("resume practice audio");
                if (!_nativeResumeRequested)
                {
                    long timestamp = checked(NativeStopwatch.GetTimestamp() + NativeStopwatch.Frequency / 2);
                    _nativeResumeRequested = _audio.TryResumeNative(timestamp);
                }
                if (!_nativeResumeRequested || !_audio.TryFinishNativeResume())
                    return;
                ReplayPlayerCapture.ResumePractice(_scene, _frame.PositionMs);
                ResumeVideo();
                _view.CollapsePracticeTimeline();
                _phase = Phase.Playing;
            }
            else if (_phase == Phase.Scheduling)
            {
                var preparing = _audio.RateAudio;
                if (!_audioScheduled && preparing?.Preparing == true)
                {
                    if (!Application.isFocused || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                    {
                        CancelPreparation("已取消音频准备。");
                        return;
                    }
                    if (_preparedFrames != preparing.Rendered)
                    {
                        _preparedFrames = preparing.Rendered;
                        SetDeadline();
                    }
                }
                RequireTime("schedule practice audio");
                if (!_audioScheduled)
                {
                    var request = new PracticeSelection(Range.StartMs, _attemptEndMs, _audioEntryMs, (double)_rate);
                    try
                    {
                        if (!_audio.TryPrepare(request, _rate) || !PrepareVideo()) return;
                    }
                    catch (Exception error) when (_rate > 1m && error is not ReplaySeekAudio.ChannelLostException)
                    {
                        ChartExtMod.Log.Warning("[Practice] " + error);
                        CancelPreparation("无法准备加速播放，请调整倍率或选段。");
                        return;
                    }
                    _scene.IfceRef0320 = (GameScene.IfceRef0321)3;
                    _audio.Schedule(_leadInMs);
                    _audioScheduled = true;
                }
                if (!_audio.TryGetTime(out _, out _))
                    return;
                _started = true;
                _view.CollapsePracticeTimeline();
                _phase = Phase.Playing;
            }
            if (_phase != Phase.Playing)
                return;
            if (!Application.isFocused)
            {
                Pause();
                return;
            }
            _gameInput.Allow(true);
            if (_adjusted)
            {
                if (!_audio.TryGetTime(out double time, out double remainingLeadMs))
                    return;
                if (!_videoStarted && remainingLeadMs <= 0d)
                {
                    ResumeVideo();
                    _videoStarted = true;
                }
                var metrics = _audio.Metrics;
                metrics?.Frame(time);
                long start = metrics != null ? PracticeRateMetrics.Timestamp() : 0;
                _frame.TickAdjusted(time, Range, (double)_rate, metrics);
                metrics?.Judge.Add(start);
            }
            else
                _frame.TickUnadjusted();
            _position = Math.Clamp(_frame.PositionMs, 0d, _adjusted ? _attemptEndMs : _duration);
            if (!_frame.Ended)
                return;
            _endingLoop = _loop && !_frame.SegmentTallyIncomplete && Application.isFocused;
            Pause(atEnd: true);
            if (_endingLoop)
            {
                if (_phase != Phase.PausePending) RestartLoop();
                return;
            }
            if (_frame.SegmentTallyIncomplete)
            {
                _loop = false;
                _notice = "本段有未完成的判定。";
                ChartExtMod.Log.Warning("[Practice] The retained notes did not finish judgment before the segment timeout.");
            }
            _phase = Phase.Ended;
        }

        private void RestartLoop()
        {
            _endingLoop = false;
            _phase = Phase.Ended;
            if (_loop && Application.isFocused && OwnsScene() && Reload(false, Range, Current)) return;
            _loop = false;
            _view.OpenPracticeMenu();
        }

        private PlaybackRange Range => _range ?? new PlaybackRange(0d, _duration);

        private bool ReadInputClock(out double chartMs, out double rate)
        {
            rate = (double)_rate;
            chartMs = _frame.PositionMs;
            if (_phase != Phase.Playing || !_adjusted)
                return _phase == Phase.Playing;
            return !_frame.Ended && _audio.TryGetTime(out chartMs, out _, advanceAudio: false) &&
                chartMs < _attemptEndMs + 2000d;
        }

        private void StartFromA(PlaybackRange draft)
        {
            if (!draft.Fits(_duration))
            {
                _notice = "起点须早于终点。";
                return;
            }
            bool full = draft.StartMs == 0d && draft.EndMs == _duration;
            if (!_started && !_adjusted && full && !_autoplay && _draftRate == 1m && _draftMirror == _activeMirror)
            {
                StartOrResumeAttempt();
                return;
            }
            Reload(normal: false, draft);
        }

        private void StartOrResumeAttempt()
        {
            _position = _started ? Math.Clamp(_pauseMs, 0d, _duration) : 0d;
            _positionChanged = false;
            _notice = null;
            _failedPreviewMs = double.NaN;
            _previewPreparedFrame = _previewBucketFrame = -1;
            _preview?.Hide();
            _previewIsVisible = false;
            ReleaseMenu();
            InputManager.CursorLockMode = InputManager.CursorMode.Locked;
            SetDeadline();
            if (!_started)
            {
                _started = true;
                _phase = Phase.InitialStart;
                _target.ArmPracticeRecording(_scene);
                _scene.IfceRef0129();
                ResumeVideo();
            }
            else if (_adjusted)
                _phase = Phase.Scheduling;
            else
            {
                _nativeResumeRequested = false;
                _phase = Phase.NativeResume;
            }
        }

        private void Pause(bool atEnd = false)
        {
            _pauseMs = _frame.PositionMs;
            _position = Math.Clamp(_pauseMs, 0d, _duration);
            _positionChanged = false;
            if (!atEnd)
                ReplayPlayerCapture.PausePractice(_scene);
            _gameInput.Allow(false);
            if (atEnd || _adjusted)
            {
                if (_adjusted && !atEnd)
                {
                    // Resume from the last judged frame, even if the DSP clock advanced before Esc.
                    if (_pauseMs < _audioEntryMs && _leadInMs > 0d)
                        _leadInMs = Math.Min(_leadInMs, (_audioEntryMs - _pauseMs) / (double)_rate);
                    else
                    {
                        _leadInMs = 0d;
                        _audioEntryMs = Math.Clamp(_pauseMs, Range.StartMs, Math.BitDecrement(_attemptEndMs));
                    }
                    _videoStarted = false;
                }
                bool paused = _audio.TryPause(_pauseMs);
                if (!paused && (!atEnd || _endingLoop)) SetDeadline();
                _phase = paused || atEnd && !_endingLoop ? Phase.Menu : Phase.PausePending;
            }
            else
            {
                SetDeadline();
                _phase = _audio.TryPauseNative(_frame.PositionMs) ? Phase.Menu : Phase.PausePending;
            }
            _audioScheduled = false;
            _pausedVideo = BackgroundSkin.CurrentReplayVideo;
            _pausedVideo?.PauseForReplay();
            InputManager.CursorLockMode = (InputManager.CursorMode)0;
            if (!_endingLoop) _view.OpenPracticeMenu();
        }

        private void ResumeVideo()
        {
            _pausedVideo?.ClearReplaySeek(play: true);
            _pausedVideo = null;
            _videoRequested = false;
        }

        private bool PrepareVideo()
        {
            if (_videoPath == null)
                return true;
            var video = BackgroundSkin.CurrentReplayVideo;
            if (video == null || !string.Equals(_videoPath, video.SourcePath, StringComparison.OrdinalIgnoreCase) ||
                !video.TryReadReplayPhase(out _, out double duration) || duration <= 0d)
                return false;
            if (!_videoRequested)
            {
                if (!video.QueueReplaySeek(_audioEntryMs / 1000d % duration))
                    return false;
                _positionedVideo = _pausedVideo = video;
                video.ApplyReplayRate((float)_rate);
                _videoRequested = true;
            }
            return ReferenceEquals(video, _positionedVideo) && video.ReplayFrameReady;
        }

        private void ReturnToNormalPlay()
        {
            _loop = false;
            if (_phase == Phase.Ended && !_adjusted && _frame.MaySubmit)
            {
                ReleaseGameControls(discardRecording: false);
                if (!_frame.TrySubmit())
                    throw new InvalidOperationException("The original practice completion was not accepted.");
                ReplayPlayerCapture.CommitPractice(_scene);
                _phase = Phase.Closed;
                return;
            }
            if (_phase == Phase.Menu && !_started && !_adjusted && !_positionChanged)
            {
                ResumeVideo();
                ReleaseGameControls();
                InputManager.CursorLockMode = InputManager.CursorMode.Locked;
                _scene.enabled = true;
                _target.ArmNormalRecording(_scene);
                _scene.IfceRef0129();
                _phase = Phase.Closed;
                return;
            }
            if (_phase == Phase.Menu && _started && !_adjusted)
            {
                StartOrResumeAttempt();
                return;
            }
            Reload(normal: true, new PlaybackRange(0d, _duration));
        }

        private bool Reload(bool normal, PlaybackRange bounds, AttemptSettings? frozen = null)
        {
            var settings = frozen ?? Draft;
            bool mirror = normal ? _nativeMirror.GetValueOrDefault() : settings.Mirror;
            bool adjusted = !normal && (bounds.StartMs != 0d || bounds.EndMs != _duration ||
                settings.Rate != 1m || settings.Auto || mirror != _nativeMirror.GetValueOrDefault());
            double position = bounds.StartMs;
            if (adjusted && _fullPreviewGeometry == null && !_adjusted)
            {
                try
                {
                    var track = _scene.track;
                    _preview ??= new ReplaySeekPreview(track, incremental: true);
                    _fullPreviewGeometry = _directions[_activeMirror ? 1 : 0] = _preview.CaptureGeometry();
                }
                catch (Exception error)
                {
                    ChartExtMod.Log.Warning("[Practice] full chart preview: " + error.Message);
                    _notice = "无法准备完整谱面预览，练习仍然暂停。";
                    return false;
                }
            }
            PracticeNativeLoad next;
            try
            {
                next = new PracticeNativeLoad(_target, _payload,
                    adjusted ? new PlaybackRange(position, bounds.EndMs) : null, normal,
                    !normal && _nativeMirror.HasValue ? mirror : null);
            }
            catch (PracticeNativeChart.EmptyRangeException)
            {
                _notice = "这段没有可判定音符，请重新选择区间。";
                return false;
            }
            try
            {
                if (_phase is Phase.Playing or Phase.InitialStart or Phase.Scheduling)
                    Pause();
            }
            catch
            {
                next.Dispose();
                throw;
            }
            _fullPreviewGeometry = _directions[mirror ? 1 : 0];
            if (adjusted && _fullPreviewGeometry == null && mirror != _activeMirror)
            {
                _afterGeometry = next;
                next = new PracticeNativeLoad(_target, _payload, null, false, mirror);
            }
            _normal = normal;
            _adjusted = adjusted;
            _activeMirror = mirror;
            _activeAutoplay = !normal && settings.Auto;
            _keepScroll = adjusted && settings.Scroll;
            _startFullOnLoad = !normal && !adjusted;
            _rate = normal ? 1m : settings.Rate;
            _range = adjusted ? bounds : null;
            _position = _audioEntryMs = position;
            _audioScheduled = false;
            _attemptEndMs = bounds.EndMs;
            _leadInMs = adjusted ? 3000d : 0d;
            _load = next;
            _notice = null;
            _loadSubmitted = _positionChanged = false;
            ReleaseGameControls();
            _phase = Phase.Loading;
            SetDeadline();
            return true;
        }

        internal void Exit()
        {
            ReleaseGameControls();
            if (!OwnsScene())
            {
                _phase = Phase.Closed;
                return;
            }
            _scene.IfceRef0322();
            _phase = Phase.Returning;
            SetDeadline();
        }

        private bool OwnsScene() => _scene != null && _scene.gameObject.scene.isLoaded &&
            GameScene.IfceRef0034?.Pointer == _scene.Pointer && _target.Matches(GameScene.IfceRef0088);

        private void CancelPreparation(string message)
        {
            _notice = message;
            _loop = false;
            _pauseMs = _audioEntryMs;
            _gameInput.Allow(false);
            _phase = _audio.TryPause(_pauseMs) ? Phase.Menu : Phase.PausePending;
            _view.OpenPracticeMenu();
            InputManager.CursorLockMode = InputManager.CursorMode.None;
            SetDeadline();
        }

        private void RefreshView()
        {
            bool visible = _phase is Phase.Menu or Phase.Ended;
            var playback = _phase == Phase.Playing ? ReplayWatchView.Playback.Playing :
                _phase == Phase.Ended ? ReplayWatchView.Playback.Ended : ReplayWatchView.Playback.Paused;
            _view?.Refresh(visible, Application.isFocused && _menuInput?.IsCurrent == true,
                visible ? _notice : _phase == Phase.Scheduling && _audio?.RateAudio?.Preparing == true
                    ? $"准备加速音频 {_audio.RateAudio.Progress}%  ·  Esc 取消" : null, _position, _duration, visible, visible, playback, _draftRate, _draftRate,
                _target.RangeKey, practiceAutoplay: _autoplay, showPracticeActions: visible,
                pausedMs: CanContinue ? _pauseMs : null, mirror: _draftMirror, loop: _loop);
            // Keep the raw Esc edge available even when the playfield has hidden all menu controls.
            if (_phase == Phase.Playing && Application.isFocused)
                _view?.SetInputAvailable(true);
        }

        private void SetDeadline() => _deadline = Time.realtimeSinceStartupAsDouble + 45d;

        private void RequireTime(string operation)
        {
            if (Time.realtimeSinceStartupAsDouble >= _deadline)
                throw new TimeoutException("Unable to " + operation + ".");
        }

        private void ReleaseMenu()
        {
            _menuInput?.Dispose();
            _menuInput = null;
        }

        private void ReleasePausedSource()
        {
            _pausedSourceInput?.Dispose();
            _pausedSourceInput = null;
            _pausedSource = null;
        }

        private void ReleaseGameControls(bool discardRecording = true)
        {
            ReleaseScroll();
            _draggingPreview = false;
            _preview?.Dispose();
            _preview = null;
            _failedPreviewMs = double.NaN;
            _previewIsVisible = false;
            _previewPreparedFrame = _previewBucketFrame = -1;
            if (discardRecording)
                ReplayPlayerCapture.DiscardPractice(_scene);
            ReleaseMenu();
            _gameInput?.Dispose();
            _gameInput = null;
            _audio?.Dispose();
            _audio = null;
            _pausedVideo?.ClearReplaySeek(play: false);
            _pausedVideo = null;
            _positionedVideo?.ResetReplayRate();
            _positionedVideo = null;
            _videoRequested = false;
            _videoStarted = false;
        }

        public void Dispose()
        {
            _phase = Phase.Closed;
            _fullPreviewGeometry = null;
            _rateCache.Current = null;
            Array.Clear(_directions, 0, _directions.Length);
            _afterGeometry?.Dispose();
            _afterGeometry = null;
            ReleaseGameControls();
            _selectionInput?.Dispose();
            _selectionInput = null;
            ReleasePausedSource();
            _load?.Dispose();
            _load = null;
            _view?.Dispose();
            _target.Dispose();
        }
    }
}
