using System;
using UnityEngine;
using UnityEngine.UI;
using Control = InFalsusChartExt.ReplayWatchPointer.Control;

namespace InFalsusChartExt
{
    internal sealed partial class ReplayWatchView : IDisposable
    {
        internal enum Playback { Playing, Paused, Seeking, Ended }

        internal readonly record struct Controls(
            bool Exit, bool Escape, bool TogglePlayback, bool DragInProgress, double? TimelineRatio, bool RangeDrag, double? AbsoluteMs, decimal? Rate,
            PlaybackRange? ApplyRange, PlaybackRange? DraftRange, bool ClearRange, bool NormalPlay, bool ToggleAutoplay, bool TogglePracticeScroll, bool ContinueOriginal, bool ToggleLoop, bool ToggleMirror);

        private readonly GameObject _root;
        private RectTransform _panel, _notice, _timelinePanel, _timeline, _fill, _handle;
        private RuntimeCanvasUi.CanvasButton _exit, _expand, _play, _back, _forward;
        private Text _noticeText, _time, _status;
        private ReplayWatchPointer _pointer;
        private string _lastNotice;
        private long _lastTimeMs = -1, _lastDurationMs = -1;
        private bool _expanded, _playAvailable, _timelineAvailable;
        private readonly bool _practice;
        private RuntimeCanvasUi.CanvasButton _steps, _targetButton, _settings, _loopButton, _mirrorButton, _reset;
        private RectTransform _choices;
        private readonly RuntimeCanvasUi.CanvasButton[] _items = new RuntimeCanvasUi.CanvasButton[4];
        private static readonly int[] Steps = { 1, 10, 100, 1000 };
        private static readonly string[] Targets = { "起点 A", "白头", "终点 B" };
        private Control _popup, _target = Control.Timeline;
        private float _layoutScale, _lastScale = 1f;
        private int _step = 10;
        private double _head;
        private decimal? _presetRate;

        private void ClosePopup()
        {
            _popup = Control.None;
            SetVisible(_choices, false);
            SetVisible(_practiceActions, false);
        }

        private void Pick(Control click)
        {
            if (click is Control.Settings or Control.TargetMenu or Control.StepMenu)
            {
                if (_popup == click) { ClosePopup(); return; }
                ClosePopup();
                _popup = click;
                if (click == Control.Settings) { SetVisible(_practiceActions, true); return; }
                bool steps = click == Control.StepMenu;
                _choices.anchoredPosition = new Vector2((steps ? 752 : 592) * _lastScale, 55);
                for (int i = 0; i < _items.Length; i++)
                {
                    SetVisible(_items[i].Rect, steps || i < 3);
                    if (steps || i < 3) _items[i].Label.text = steps ? Steps[i] + " ms" : Targets[i];
                }
                SetVisible(_choices, true);
                return;
            }
            if (click is >= Control.Step1 and <= Control.Step1000)
            {
                _step = Steps[(int)click - (int)Control.Step1];
                _steps.Label.text = _step + " ms ▲";
            }
            if (click is >= Control.PickA and <= Control.PickB)
                _target = click == Control.PickA ? Control.RangeStart : click == Control.PickB ? Control.RangeEnd : Control.Timeline;
            if (click != Control.None && click != Control.MenuBackground &&
                click is not (Control.PracticeMirror or Control.PracticeScroll or Control.PracticeAutoplay))
                ClosePopup();
        }

        private Control HitPopup(Vector2 position)
        {
            if (_popup == Control.Settings)
            {
                if (RuntimeCanvasUi.Contains(_reset, position)) return Control.ResetRange;
                if (_practice)
                {
                    if (RuntimeCanvasUi.Contains(_mirrorButton, position)) return Control.PracticeMirror;
                    if (RuntimeCanvasUi.Contains(_normal, position)) return Control.NormalPlay;
                    if (RuntimeCanvasUi.Contains(_keepScroll, position)) return Control.PracticeScroll;
                    if (RuntimeCanvasUi.Contains(_autoplay, position)) return Control.PracticeAutoplay;
                }
                return Control.Outside;
            }
            if (_popup != Control.None)
            {
                for (int i = 0; i < _items.Length; i++)
                    if (RuntimeCanvasUi.Contains(_items[i], position))
                        return (_popup == Control.StepMenu ? Control.Step1 : Control.PickA) + i;
                return Control.Outside;
            }
            if (RuntimeCanvasUi.Contains(_targetButton, position)) return Control.TargetMenu;
            if (RuntimeCanvasUi.Contains(_steps, position)) return Control.StepMenu;
            if (RuntimeCanvasUi.Contains(_settings, position)) return Control.Settings;
            if (_practice && RuntimeCanvasUi.Contains(_loopButton, position)) return Control.PracticeLoop;
            return Control.None;
        }

        internal ReplayWatchView(bool practice = false)
        {
            _practice = practice;
            _expanded = practice;
            _root = RuntimeCanvasUi.CreateCanvas(practice ? "IFCE_Practice" : "IFCE_ReplayWatch", short.MaxValue).gameObject;
        }

        internal bool PointerInFlight => _pointer?.InFlight == true;
        internal void OpenPracticeMenu()
        {
            if (_practice)
                _expanded = true;
        }

        internal void CollapsePracticeTimeline()
        {
            if (_practice)
            {
                _expanded = false;
                CloseSpeed();
                CloseRange();
                ClosePopup();
            }
        }

        internal Controls ReadControls(bool ownsInput, bool keyboardPlayback = true)
        {
#if LAYER_CANVAS
            ownsInput &= Application.isFocused;
#endif
            SetInputAvailable(ownsInput);
            if (!ownsInput || _pointer == null)
                return default;

            var frame = _pointer.Read();
            if (_editingRangeName) frame = FilterNameKeys(frame);
            bool menuWasOpen = CapturesEscape;
            if (frame.CancelEdit) ClosePopup();
            if (_timelinePanel != null) Pick(frame.Click);
            _presetRate = null;
            if (frame.Click == ReplayWatchPointer.Control.Expand)
            {
                _expanded = !_expanded;
                if (!_expanded)
                {
                    CloseSpeed();
                    CloseRange();
                    ClosePopup();
                }
            }
            decimal? rate = ReadSpeedControls(frame);
            var range = ReadRangeControls(frame);
            double? ratio = null;
            if (_timeline != null && frame.TimelinePosition is Vector2 position &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_timeline, position, null, out var local))
            {
                Rect rect = _timeline.rect;
                if (rect.width > 0f)
                    ratio = Mathf.Clamp01((local.x - rect.xMin) / rect.width);
            }
            bool rangeDrag = frame.DragControl is ReplayWatchPointer.Control.RangeStart or ReplayWatchPointer.Control.RangeEnd;
            if (rangeDrag && ratio is double cursor && DraftRange.HasValue)
                ratio = MoveRangeCursor(frame.DragControl, cursor);
            double? absolute = null;
            if (ratio.HasValue)
            {
                _target = frame.DragControl;
                if (rangeDrag)
                {
                    absolute = _target == Control.RangeStart ? _rangeA : _rangeB;
                    ratio = null;
                }
            }
            if (frame.Click is Control.StepBack or Control.StepForward)
            {
                int delta = frame.Click == Control.StepBack ? -_step : _step;
                rangeDrag = _target is Control.RangeStart or Control.RangeEnd;
                double before = _target == Control.RangeStart ? _rangeA : _target == Control.RangeEnd ? _rangeB : _head;
                double requested = Math.Floor(before) + delta;
                absolute = rangeDrag ? SetBoundary(_target, requested) : Math.Clamp(requested, 0d, _rangeDuration);
            }
            return new Controls(
                frame.Click == ReplayWatchPointer.Control.Exit, frame.CancelEdit,
                !menuWasOpen && !frame.DragInProgress &&
                    (keyboardPlayback && frame.TogglePlayback || frame.Click == ReplayWatchPointer.Control.Play),
                frame.DragInProgress,
                ratio, rangeDrag,
                absolute, _presetRate ?? rate, range,
                DraftRange,
                frame.Click == Control.ResetRange,
                frame.Click == ReplayWatchPointer.Control.NormalPlay,
                frame.Click == ReplayWatchPointer.Control.PracticeAutoplay,
                frame.Click == ReplayWatchPointer.Control.PracticeScroll,
                !menuWasOpen && !frame.DragInProgress && frame.Click == Control.ContinueOriginal,
                frame.Click == Control.PracticeLoop, frame.Click == Control.PracticeMirror);
        }

        private PlaybackRange? DraftRange =>
            _rangeChart.HasValue && new PlaybackRange(_rangeA, _rangeB).Fits(_rangeDuration)
                ? new PlaybackRange(_rangeA, _rangeB) : null;

        internal void SetInputAvailable(bool available)
        {
            _pointer?.SetAvailable(available);
            if (!available)
            {
                CloseSpeed();
                CloseRange();
                ClosePopup();
            }
        }

        internal void Refresh(
            bool visible, bool ownsInput, string notice, double timeMs, double durationMs,
            bool timelineAvailable, bool playAvailable, Playback playback, decimal activeRate, decimal requestedRate,
            PlaybackRanges.ChartKey? rangeChart = null, bool practiceAutoplay = false, bool showPracticeActions = false, double? pausedMs = null, bool mirror = false, bool loop = false)
        {
            if (visible && _panel == null)
            {
                var topRight = new Vector2(1f, 1f);
                _panel = RuntimeCanvasUi.CreatePanel(_root.transform, new Vector2(168f, 54f),
                    new Vector2(-24f, -24f), new Color(0, 0, 0, .84f), topRight, topRight);
                _exit = RuntimeCanvasUi.CreateButton(_panel, _practice ? "退出练习" : "退出回放", new Vector2(152f, 38f),
                    new Vector2(8f, -8f), null);
                _expand = RuntimeCanvasUi.CreateButton(_root.transform, "打开进度条",
                    new Vector2(152f, 38f), Vector2.zero, null);
                _expand.Rect.anchorMin = _expand.Rect.anchorMax = _expand.Rect.pivot = new Vector2(1f, .5f);
                _expand.Rect.anchoredPosition = new Vector2(-24f, 0f);
                _pointer = new ReplayWatchPointer(Hit, GrabOffset);
            }
            SetVisible(_panel, visible);
            SetVisible(_expand?.Rect, visible);
            _timelineAvailable = timelineAvailable;
            _playAvailable = playAvailable;
            SetInputAvailable(visible && ownsInput);
            if (visible && _expanded)
            {
                if (_timelinePanel == null)
                    CreateTimeline();
                UpdateTimeline(timeMs, durationMs, playback);
                RefreshSpeed(activeRate, requestedRate);
                RefreshRange(rangeChart, durationMs);
                if (_practice)
                {
                    SetVisible(_practiceActions, showPracticeActions && _popup == Control.Settings);
                    string mirrorText = mirror ? "镜像  开" : "镜像  关";
                    if (_mirrorButton.Label.text != mirrorText) _mirrorButton.Label.text = mirrorText;
                    string loopText = loop ? "循环  开" : "循环  关";
                    if (_loopButton.Label.text != loopText) _loopButton.Label.text = loopText;
                    _loopButton.Label.color = loop ? new Color(.46f, .94f, .87f) : Color.white;
                    RefreshPracticeTimes(pausedMs);
                    string scroll = OptionsOverlay.PracticeKeepScrollSpeed ? "保持流速 开" : "保持流速 关";
                    if (_keepScroll.Label.text != scroll) _keepScroll.Label.text = scroll;
                    string label = practiceAutoplay ? "AutoPlay 开" : "AutoPlay 关";
                    if (_autoplay.Label.text != label) _autoplay.Label.text = label;
                }
            }
            SetVisible(_timelinePanel, visible && _expanded);
            if (_expand != null)
            {
                string label = _expanded ? "收起进度条" : "打开进度条";
                if (_expand.Label.text != label)
                    _expand.Label.text = label;
            }

            if (visible && !_expanded && playback == Playback.Seeking && notice == null)
                notice = "正在定位回放…";
            if (_practice && CapturesEscape || visible && _expanded && playback == Playback.Ended && notice == "回放已结束")
                notice = null;
            if (!string.IsNullOrEmpty(notice))
            {
                if (_notice == null)
                {
                    var bottom = new Vector2(.5f, 0);
                    _notice = RuntimeCanvasUi.CreatePanel(_root.transform, new Vector2(520f, 52f),
                        new Vector2(0f, 212f), new Color(0, 0, 0, .84f), bottom, bottom);
                    _noticeText = RuntimeCanvasUi.CreateText(_notice, "", 16, new Vector2(484f, 40f),
                        new Vector2(18f, -6f));
                }
                if (_lastNotice != notice)
                    _noticeText.text = notice;
            }
            _lastNotice = notice;
            SetVisible(_notice, !string.IsNullOrEmpty(notice));
        }

        private void CreateTimeline()
        {
            _timelinePanel = RuntimeCanvasUi.CreatePanel(_root.transform, Vector2.zero,
                Vector2.zero, new Color(0, 0, 0, .84f));
            _timelinePanel.anchorMin = Vector2.zero;
            _timelinePanel.anchorMax = Vector2.right;
            _timelinePanel.offsetMin = new Vector2(24f, 24f);
            _timelinePanel.offsetMax = new Vector2(-24f, 176f);

            _timeline = RuntimeCanvasUi.CreatePanel(_timelinePanel, Vector2.zero,
                Vector2.zero, new Color(.16f, .16f, .16f, .96f));
            _timeline.anchorMin = Vector2.up;
            _timeline.anchorMax = Vector2.one;
            _timeline.offsetMin = new Vector2(28f, -62f);
            _timeline.offsetMax = new Vector2(-28f, -36f);
            _fill = RuntimeCanvasUi.CreatePanel(_timeline, Vector2.zero, Vector2.zero,
                new Color(.59f, .73f, .95f, .95f));
            _fill.anchorMin = Vector2.zero;
            _fill.anchorMax = new Vector2(0f, 1f);
            _handle = RuntimeCanvasUi.CreatePanel(_timeline, new Vector2(44f, 26f), Vector2.zero,
                Color.clear, new Vector2(0f, .5f), new Vector2(.5f, .5f));
            RuntimeCanvasUi.CreatePanel(_handle, new Vector2(14f, 26f), Vector2.zero,
                Color.white, new Vector2(.5f,.5f), new Vector2(.5f,.5f));
            RuntimeCanvasUi.CanvasButton Tool(string name, float x, float width) =>
                RuntimeCanvasUi.CreateButton(_timelinePanel, name, new Vector2(width, 38), new Vector2(x, -105), null);
            _play = Tool("播放", 12, 114);
            _time = RuntimeCanvasUi.CreateText(_timelinePanel, "", 16, new Vector2(258, 38),
                new Vector2(352, -105), TextAnchor.MiddleCenter);
            _targetButton = Tool("白头 ▲", 622, 96);
            _back = Tool("−", 724, 46);
            _steps = Tool("10 ms ▲", 776, 108);
            _forward = Tool("+", 890, 46);
            _settings = Tool("设置", 0, 76);
            _settings.Rect.anchorMin = _settings.Rect.anchorMax = _settings.Rect.pivot = Vector2.one;
            _settings.Rect.anchoredPosition = new Vector2(-12, -105);
            _status = RuntimeCanvasUi.CreateText(_timelinePanel, "", 15, new Vector2(104f, 38f),
                Vector2.zero, TextAnchor.MiddleRight);
            var statusRect = _status.GetComponent<RectTransform>();
            statusRect.anchorMin = statusRect.anchorMax = statusRect.pivot = Vector2.one;
            statusRect.anchoredPosition = new Vector2(-98f, -105f);
            CreateSpeedMenu();
            CreateRangeMenu();
            _choices = RuntimeCanvasUi.CreatePanel(_timelinePanel, new Vector2(154, 174), Vector2.zero,
                new Color(.035f, .043f, .062f, .99f), Vector2.zero, Vector2.zero);
            for (int i = 0; i < 4; i++)
                _items[i] = RuntimeCanvasUi.CreateButton(_choices, "", new Vector2(138, 36), new Vector2(8, -8 - i * 41), null);
            ClosePopup();
        }

        private void UpdateTimeline(double timeMs, double durationMs, Playback playback)
        {
            _head = timeMs;
            bool narrow = _timelinePanel.rect.width < 1610;
            SetVisible(_status.GetComponent<RectTransform>(), !narrow);
            float width = _timelinePanel.rect.width;
            float scale = Math.Min(1f, Math.Max(.35f, (Math.Min(width * .78f, width - 238f) - 70f) / 1054f));
            if (scale != _layoutScale)
            {
                _layoutScale = scale;
                _speed.Rect.anchoredPosition = new Vector2(Math.Min(0f, width * .22f - 238f), -105);
                _rangeButton.Rect.anchoredPosition = _speed.Rect.anchoredPosition + new Vector2(64,0);
                foreach (var rect in new[] { _time.GetComponent<RectTransform>(), _play.Rect, _continueOriginal?.Rect,
                    _targetButton.Rect, _back.Rect, _steps.Rect, _forward.Rect, _loopButton?.Rect })
                {
                    if (rect == null) continue;
                    rect.anchoredPosition = new Vector2(rect.anchoredPosition.x / _lastScale * scale, -105);
                    rect.localScale = new Vector3(scale, 1, 1);
                }
                _lastScale = scale;
            }
            string target = _target == Control.RangeStart ? "起点 A ▲" : _target == Control.RangeEnd ? "终点 B ▲" : "白头 ▲";
            if (_targetButton.Label.text != target) _targetButton.Label.text = target;
            double duration = Math.Max(0d, durationMs);
            float ratio = duration > 0d ? (float)Math.Clamp(timeMs / duration, 0d, 1d) : 0f;
            _fill.anchorMax = new Vector2(ratio, 1f);
            _handle.anchorMin = _handle.anchorMax = new Vector2(ratio, .5f);
            SetButtonAvailable(_play, _playAvailable);
            SetButtonAvailable(_back, _timelineAvailable);
            SetButtonAvailable(_forward, _timelineAvailable);
            string toggle = playback == Playback.Playing ? "暂停" : _practice ? "从 A 开始" : "播放";
            if (_play.Label.text != toggle)
                _play.Label.text = toggle;
            string status = playback == Playback.Seeking ? "正在定位…" :
                playback == Playback.Ended ? (_practice ? "本段结束" : "回放已结束") : string.Empty;
            if (_status.text != status)
                _status.text = status;

            long time = (long)Math.Clamp(timeMs, 0d, duration);
            long total = (long)duration;
            if (_lastTimeMs != time || _lastDurationMs != total)
            {
                _lastTimeMs = time;
                _lastDurationMs = total;
                _time.text = _practice ? "预览  " + FormatTime(time) :
                    FormatTime(time) + " / " + FormatTime(total);
            }
        }

        private static string FormatTime(long milliseconds) =>
            FormattableString.Invariant(
                $"{milliseconds / 3600000:D2}:{milliseconds / 60000 % 60:D2}:{milliseconds / 1000 % 60:D2}:{milliseconds % 1000:D3}");

        private float GrabOffset(ReplayWatchPointer.Control target, Vector2 position)
        {
            RectTransform cursor = target switch
            {
                ReplayWatchPointer.Control.RangeStart => _rangeStartCursor,
                ReplayWatchPointer.Control.RangeEnd => _rangeEndCursor,
                ReplayWatchPointer.Control.Timeline when
                    RectTransformUtility.RectangleContainsScreenPoint(_handle, position, null) => _handle,
                _ => null
            };
            return cursor == null ? 0f : position.x - RectTransformUtility.WorldToScreenPoint(null, cursor.position).x;
        }

        private ReplayWatchPointer.Control Hit(Vector2 position)
        {
            if (_panel == null || !_panel.gameObject.activeInHierarchy)
                return ReplayWatchPointer.Control.None;
#if LAYER_CANVAS
            // An outside click belongs to the open popup, even above exit or expand.
            if (_rangeOpen) return HitRange(position);
            if (_speedOpen) return HitSpeed(position);
            if (_popup != Control.None) return HitPopup(position);
#endif
            if (RuntimeCanvasUi.Contains(_exit, position))
                return ReplayWatchPointer.Control.Exit;
            if (RuntimeCanvasUi.Contains(_expand, position))
                return ReplayWatchPointer.Control.Expand;
            if (_expanded && _timelinePanel != null && _timelinePanel.gameObject.activeInHierarchy)
            {
                if (!_rangeOpen && !_speedOpen && _timelineAvailable)
                {
                    var hit = HitPopup(position);
                    if (hit != Control.None) return hit;
                }
                if (_rangeOpen) return HitRange(position);
                var speed = HitSpeed(position);
                if (speed != ReplayWatchPointer.Control.None) return speed;
                var range = HitRange(position);
                if (range != ReplayWatchPointer.Control.None) return range;
                if (_playAvailable && RuntimeCanvasUi.Contains(_play, position))
                    return ReplayWatchPointer.Control.Play;
                if (_timelineAvailable)
                {
                    if (RuntimeCanvasUi.Contains(_back, position))
                        return Control.StepBack;
                    if (RuntimeCanvasUi.Contains(_forward, position))
                        return Control.StepForward;
                    if (RectTransformUtility.RectangleContainsScreenPoint(_handle, position, null) ||
                        RectTransformUtility.RectangleContainsScreenPoint(_timeline, position, null))
                        return ReplayWatchPointer.Control.Timeline;
                }
            }
            return ReplayWatchPointer.Control.None;
        }

        private static void SetVisible(RectTransform panel, bool visible)
        {
            if (panel != null && panel.gameObject.activeSelf != visible)
                panel.gameObject.SetActive(visible);
        }

        private static void SetButtonAvailable(RuntimeCanvasUi.CanvasButton button, bool available)
        {
            var color = available ? Color.white : new Color(.62f, .62f, .62f, 1f);
            if (button.Label.color != color)
                button.Label.color = color;
        }

        public void Dispose()
        {
            try
            {
                EndNameEdit();
                _pointer?.Dispose();
            }
            finally
            {
                if (_root != null)
                {
                    _root.SetActive(false);
                    UnityEngine.Object.Destroy(_root);
                }
            }
        }
    }
}
