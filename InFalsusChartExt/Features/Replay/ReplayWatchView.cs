using System;
using UnityEngine;
using UnityEngine.UI;

namespace InFalsusChartExt
{
    internal sealed partial class ReplayWatchView : IDisposable
    {
        internal enum Playback { Playing, Paused, Seeking, Ended }

        internal readonly record struct Controls(
            bool Exit, bool Escape, bool TogglePlayback, bool DragInProgress, double? TimelineRatio, bool RangeDrag, int StepMs, decimal? Rate,
            PlaybackRange? ApplyRange, PlaybackRange? DraftRange, bool ClearRange, bool NormalPlay, bool ToggleAutoplay, bool TogglePracticeScroll, bool ContinueOriginal);

        private readonly GameObject _root;
        private RectTransform _panel, _notice, _timelinePanel, _timeline, _fill, _handle;
        private RuntimeCanvasUi.CanvasButton _exit, _expand, _play, _back, _forward;
        private Text _noticeText, _time, _status;
        private ReplayWatchPointer _pointer;
        private string _lastNotice;
        private long _lastTimeMs = -1, _lastDurationMs = -1;
        private bool _expanded, _playAvailable, _timelineAvailable;
        private readonly bool _practice;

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
            }
        }

        internal Controls ReadControls(bool ownsInput, bool keyboardPlayback = true)
        {
            SetInputAvailable(ownsInput);
            if (!ownsInput || _pointer == null)
                return default;

            var frame = _pointer.Read();
            if (frame.Click == ReplayWatchPointer.Control.Expand)
            {
                _expanded = !_expanded;
                if (!_expanded)
                {
                    CloseSpeed();
                    CloseRange();
                }
            }
            bool menuWasOpen = CapturesEscape;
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
            return new Controls(
                frame.Click == ReplayWatchPointer.Control.Exit, frame.CancelEdit,
                !menuWasOpen && !frame.DragInProgress &&
                    (keyboardPlayback && frame.TogglePlayback || frame.Click == ReplayWatchPointer.Control.Play),
                frame.DragInProgress,
                ratio, rangeDrag,
                frame.Click == ReplayWatchPointer.Control.BackFive ? -5000 :
                    frame.Click == ReplayWatchPointer.Control.ForwardFive ? 5000 : 0, rate, range,
                DraftRange,
                frame.Click is ReplayWatchPointer.Control.ClearRange or ReplayWatchPointer.Control.ResetRange,
                frame.Click == ReplayWatchPointer.Control.NormalPlay,
                frame.Click == ReplayWatchPointer.Control.PracticeAutoplay,
                frame.Click == ReplayWatchPointer.Control.PracticeScroll,
                !menuWasOpen && !frame.DragInProgress && frame.Click == ReplayWatchPointer.Control.ContinueOriginal);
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
            }
        }

        internal void Refresh(
            bool visible, bool ownsInput, string notice, double timeMs, double durationMs,
            bool timelineAvailable, bool playAvailable, Playback playback, decimal activeRate, decimal requestedRate,
            PlaybackRanges.ChartKey? rangeChart = null, bool practiceAutoplay = false, bool showPracticeActions = false, double? pausedMs = null)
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
                    SetVisible(_practiceActions, showPracticeActions);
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
                        new Vector2(0f, _practice ? 202f : 130f), new Color(0, 0, 0, .84f), bottom, bottom);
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
            _timelinePanel.offsetMax = new Vector2(-24f, 108f);

            _timeline = RuntimeCanvasUi.CreatePanel(_timelinePanel, Vector2.zero,
                Vector2.zero, new Color(.16f, .16f, .16f, .96f));
            _timeline.anchorMin = Vector2.up;
            _timeline.anchorMax = Vector2.one;
            _timeline.offsetMin = new Vector2(8f, -29f);
            _timeline.offsetMax = new Vector2(-8f, -7f);
            _fill = RuntimeCanvasUi.CreatePanel(_timeline, Vector2.zero, Vector2.zero,
                new Color(.59f, .73f, .95f, .95f));
            _fill.anchorMin = Vector2.zero;
            _fill.anchorMax = new Vector2(0f, 1f);
            _handle = RuntimeCanvasUi.CreatePanel(_timeline, new Vector2(5f, 22f), Vector2.zero,
                Color.white, new Vector2(0f, .5f), new Vector2(.5f, .5f));
            _play = RuntimeCanvasUi.CreateButton(_timelinePanel, "播放", new Vector2(78f, 38f),
                new Vector2(8f, -37f), null);
            _back = RuntimeCanvasUi.CreateButton(_timelinePanel, "−5 秒", new Vector2(68f, 38f),
                new Vector2(94f, -37f), null);
            _time = RuntimeCanvasUi.CreateText(_timelinePanel, "", 16, new Vector2(232f, 38f),
                new Vector2(170f, -37f), TextAnchor.MiddleCenter);
            _forward = RuntimeCanvasUi.CreateButton(_timelinePanel, "+5 秒", new Vector2(68f, 38f),
                new Vector2(410f, -37f), null);
            _status = RuntimeCanvasUi.CreateText(_timelinePanel, "", 16, new Vector2(140f, 38f),
                Vector2.zero, TextAnchor.MiddleRight);
            var statusRect = _status.GetComponent<RectTransform>();
            statusRect.anchorMin = statusRect.anchorMax = statusRect.pivot = Vector2.one;
            statusRect.anchoredPosition = new Vector2(-12f, -37f);
            CreateSpeedMenu();
            CreateRangeMenu();
        }

        private void UpdateTimeline(double timeMs, double durationMs, Playback playback)
        {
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
            if (RuntimeCanvasUi.Contains(_exit, position))
                return ReplayWatchPointer.Control.Exit;
            if (RuntimeCanvasUi.Contains(_expand, position))
                return ReplayWatchPointer.Control.Expand;
            if (_expanded && _timelinePanel != null && _timelinePanel.gameObject.activeInHierarchy)
            {
                var speed = HitSpeed(position);
                if (speed != ReplayWatchPointer.Control.None) return speed;
                var range = HitRange(position);
                if (range != ReplayWatchPointer.Control.None) return range;
                if (_playAvailable && RuntimeCanvasUi.Contains(_play, position))
                    return ReplayWatchPointer.Control.Play;
                if (_timelineAvailable)
                {
                    if (RuntimeCanvasUi.Contains(_back, position))
                        return ReplayWatchPointer.Control.BackFive;
                    if (RuntimeCanvasUi.Contains(_forward, position))
                        return ReplayWatchPointer.Control.ForwardFive;
                    if (RectTransformUtility.RectangleContainsScreenPoint(_timeline, position, null))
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
            try { _pointer?.Dispose(); }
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
