using System;
using UnityEngine;
using Keyboard = UnityEngine.InputSystem.Keyboard;
#if MELONLOADER
using Il2Cpp_b;
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.NativeTime;
#elif BEPINEX
using _b;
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
        private readonly _nG _payload;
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
        private PracticeNativeFrame _frame;
        private ReplaySeekPreview _preview;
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
        private double _audioEntryMs, _leadInMs, _attemptStartMs, _attemptEndMs;
        private string _notice;
        private decimal _rate = 1m;
        private PlaybackRange? _range;
        private bool _rangeCursorPreview, _rangeResetPending;
        private ReplaySeekPreview.Geometry _fullPreviewGeometry;
        private double _failedPreviewMs = double.NaN;
        private Exception _failure;
        private bool _failed;
        private bool _autoplay;
        private bool _activeAutoplay;

        internal PracticeNativeVisit(SongSelectScene source, _nG payload, PracticeNativeTarget target)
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

        internal PracticeNativeVisit(GameScene source, _nG payload, PracticeNativeTarget target)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            try
            {
                _payload = OwnedCustomSceneFlow.CopyPayload(payload);
                _pausedSourceInput = ReplayInputLease.TakeForPracticePause(source) ??
                    throw new InvalidOperationException("The native pause menu lost input ownership.");
                _pausedSource = source;
                _duration = LogicalNotePlayer._Qe._Xe;
                var judge = GameScene._DN;
                var worker = source._gN;
                double pausedMs = Il2Cpp_E._VD._wz(worker, GameScene._Nk(), judge._VEA / 1000d, judge._wEA) * 1000d;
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
                    if (_load?.IsPending == true || CoreScene._C)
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
                    if (!OwnsScene() && !CoreScene._C)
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
                    _preview ??= new ReplaySeekPreview(track, _fullPreviewGeometry);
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

        internal void FilterPreviewBuckets(Il2CppSystem.Collections.Generic.Dictionary<Il2Cpp_b._CA,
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
                _preview.Publish();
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
                if (!_load.Prepare())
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
            _load.Dispose();
            _load = null;
            if (_normal)
            {
                _phase = Phase.Closed;
                return;
            }
            _frame = new PracticeNativeFrame(_scene);
            _gameInput = PracticeNativeInput.Take(_scene, _frame, ReadInputClock, error => _failure = error);
            _audio = new PracticeNativeAudio(_target.Audio, _target.RetainAudioSource, _target.IsCustom);
            if (_duration == 0d)
                _duration = LogicalNotePlayer._Qe._Xe;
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
                _phase = Phase.Scheduling;
            }
            else
            {
                InputManager.CursorLockMode = InputManager.CursorMode.None;
                _phase = Phase.Menu;
            }
        }

        private void AdvanceGame()
        {
            if (!_adjusted)
            {
                double duration = LogicalNotePlayer._Qe._Xe;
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
            bool acceptsControls = Application.isFocused && (!menu || _menuInput?.IsCurrent == true);
            bool editing = _view.CapturesEscape;
            var controls = _view.ReadControls(acceptsControls, keyboardPlayback: _phase != Phase.Playing);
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
            if (controls.ToggleAutoplay && menu)
            {
                _autoplay = !_autoplay;
                return;
            }
            if (controls.ClearRange)
            {
                if (!menu)
                    Pause();
                _rangeResetPending |= _range.HasValue;
                _range = null;
                return;
            }
            if ((controls.ApplyRange.HasValue && (menu || _phase == Phase.Playing) || menu && controls.TogglePlayback) &&
                (controls.ApplyRange ?? controls.DraftRange) is { } range && range.Fits(_duration))
            {
                PlaybackRange? requested = range.StartMs == 0d && range.EndMs == _duration ? null : range;
                if (controls.ApplyRange.HasValue || requested != _range || _rangeResetPending)
                {
                    var previousRange = _range;
                    double previousPosition = _position;
                    _position = _positionChanged && !_rangeCursorPreview && range.Contains(_position)
                        ? _position : range.StartMs;
                    _range = requested;
                    if (!Reload(normal: false, startFromPosition: requested.HasValue || _position > 0d))
                    {
                        _range = previousRange;
                        _position = previousPosition;
                    }
                    return;
                }
                if (_rangeCursorPreview)
                {
                    _position = range.StartMs;
                    _positionChanged = true;
                }
            }
            if (controls.Rate is >= .5m and <= 2m && controls.Rate.Value != _rate)
            {
                decimal previousRate = _rate;
                _rate = controls.Rate.Value;
                if (!Reload(normal: false, startFromPosition: true))
                    _rate = previousRate;
                return;
            }
            if (controls.TimelineRatio.HasValue || controls.StepMs != 0)
            {
                if (!menu)
                    Pause();
                var bounds = controls.DraftRange ?? Range;
                double requested = controls.TimelineRatio is double ratio ? ratio * _duration : _position + controls.StepMs;
                _position = Math.Clamp(requested, bounds.StartMs, bounds.EndMs);
                _rangeCursorPreview = controls.RangeDrag;
                _positionChanged = true;
                return;
            }
            if ((controls.TogglePlayback || escape) && !controls.DragInProgress)
            {
                if (_phase == Phase.Playing)
                    Pause();
                else if (menu)
                    PlayFromMenu();
            }

            if (_phase == Phase.InitialStart)
            {
                RequireTime("start native practice");
                if ((int)GameScene._Nk() != 3 || GameScene._nk()?._GiA() != true)
                    return;
                _view.CollapsePracticeTimeline();
                _phase = Phase.Playing;
            }
            else if (_phase == Phase.PausePending)
            {
                RequireTime("pause practice audio");
                if (_audio.TryPauseNative(_frame.PositionMs))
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
                RequireTime("schedule practice audio");
                if (!_audioScheduled)
                {
                    var request = new PracticeSelection(Range.StartMs, _attemptEndMs, _audioEntryMs, (double)_rate);
                    if (!_audio.TryPrepare(request) || !PrepareVideo())
                        return;
                    _scene._lN = (GameScene._nB)3;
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
                _frame.TickAdjusted(time, _attemptEndMs);
            }
            else
                _frame.TickUnadjusted();
            _position = Math.Clamp(_frame.PositionMs, 0d, _adjusted ? _attemptEndMs : _duration);
            if (!_frame.Ended)
                return;
            Pause(atEnd: true);
            if (_frame.SegmentTallyIncomplete)
            {
                _notice = "本段有未完成的判定。";
                ChartExtMod.Log.Warning("[Practice] The retained notes did not finish judgment before the segment timeout.");
            }
            _phase = Phase.Ended;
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

        private void PlayFromMenu()
        {
            bool automationChanged = _autoplay != _activeAutoplay;
            if (_positionChanged || _phase == Phase.Ended || automationChanged)
            {
                if (_phase == Phase.Ended && !_positionChanged)
                    _position = _adjusted ? _attemptStartMs : Range.StartMs;
                Reload(normal: false, startFromPosition: _positionChanged || _adjusted || automationChanged);
                return;
            }
            ReleaseMenu();
            InputManager.CursorLockMode = InputManager.CursorMode.Locked;
            SetDeadline();
            if (!_started)
            {
                _started = true;
                _phase = Phase.InitialStart;
                _target.ArmPracticeRecording(_scene);
                _scene._eVA();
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
            if (!atEnd)
                ReplayPlayerCapture.PausePractice(_scene);
            _gameInput.Allow(false);
            if (atEnd || _adjusted)
            {
                if (_adjusted && !atEnd && _audio.TryGetTime(out double clock, out double remainingLeadMs, advanceAudio: false))
                {
                    _leadInMs = remainingLeadMs;
                    if (remainingLeadMs <= 0d)
                        _audioEntryMs = Math.Clamp(clock, 0d, Math.BitDecrement(_attemptEndMs));
                    _videoStarted = false;
                }
                _audio.TryPause(_frame.PositionMs);
                _phase = Phase.Menu;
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
            _view.OpenPracticeMenu();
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
                _scene._eVA();
                _phase = Phase.Closed;
                return;
            }
            if (_phase == Phase.Menu && _started && !_adjusted)
            {
                _position = Math.Clamp(_frame.PositionMs, 0d, _duration);
                _positionChanged = false;
                _autoplay = _activeAutoplay;
                PlayFromMenu();
                return;
            }
            Reload(normal: true, startFromPosition: false);
        }

        private bool Reload(bool normal, bool startFromPosition)
        {
            bool adjusted = !normal && (startFromPosition || _autoplay);
            var bounds = Range;
            double position = adjusted ? Math.Clamp(_position, bounds.StartMs, Math.BitDecrement(bounds.EndMs)) : 0d;
            if (adjusted && _fullPreviewGeometry == null && !_adjusted)
            {
                try
                {
                    var track = _scene.track;
                    _preview ??= new ReplaySeekPreview(track);
                    _fullPreviewGeometry = _preview.CaptureGeometry();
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
                    adjusted ? new PlaybackRange(position, bounds.EndMs) : null, normal);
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
            _normal = normal;
            _adjusted = adjusted;
            _activeAutoplay = !normal && _autoplay;
            _position = _audioEntryMs = _attemptStartMs = position;
            _attemptEndMs = bounds.EndMs;
            _leadInMs = adjusted ? 3000d : 0d;
            _load = next;
            _notice = null;
            _loadSubmitted = _positionChanged = _rangeCursorPreview = _rangeResetPending = false;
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
            _scene._Sk();
            _phase = Phase.Returning;
            SetDeadline();
        }

        private bool OwnsScene() => _scene != null && _scene.gameObject.scene.isLoaded &&
            GameScene._xn?.Pointer == _scene.Pointer && _target.Matches(GameScene._dN);

        private void RefreshView()
        {
            bool visible = _phase is Phase.Menu or Phase.Playing or Phase.Ended;
            var playback = _phase == Phase.Playing ? ReplayWatchView.Playback.Playing :
                _phase == Phase.Ended ? ReplayWatchView.Playback.Ended : ReplayWatchView.Playback.Paused;
            _view?.Refresh(visible, Application.isFocused && (_phase == Phase.Playing || _menuInput?.IsCurrent == true),
                visible ? _notice : null, _position, _duration, visible, visible, playback, _rate, _rate,
                _target.RangeKey, practiceAutoplay: _autoplay, showPracticeActions: _phase is Phase.Menu or Phase.Ended);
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
