using System;
using UnityEngine;
using UnityEngine.UI;

namespace InFalsusChartExt
{
    internal sealed class ReplayWatchView : IDisposable
    {
        internal readonly record struct Controls(
            bool Exit, bool Play, bool TimelineStarted, bool TimelineEnded, double? TimelineRatio);

        private readonly GameObject _root;
        private RectTransform _panel, _notice, _timelinePanel, _timeline, _fill, _handle;
        private RuntimeCanvasUi.CanvasButton _exit, _expand, _play;
        private Text _noticeText, _time;
        private ReplayWatchPointer _pointer;
        private string _lastNotice;
        private long _lastTimeMs = -1, _lastDurationMs = -1;
        private bool _expanded, _playAvailable, _timelineAvailable;

        internal ReplayWatchView() =>
            _root = RuntimeCanvasUi.CreateCanvas("IFCE_ReplayWatch", short.MaxValue).gameObject;

        internal bool PointerInFlight => _pointer?.InFlight == true;

        internal Controls ReadControls(bool ownsInput)
        {
            SetInputAvailable(ownsInput);
            if (!ownsInput || _pointer == null)
                return default;

            var frame = _pointer.Read();
            if (frame.Click == ReplayWatchPointer.Control.Expand)
                _expanded = !_expanded;
            double? ratio = null;
            if (_timeline != null && frame.TimelinePosition is Vector2 position &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_timeline, position, null, out var local))
            {
                Rect rect = _timeline.rect;
                if (rect.width > 0f)
                    ratio = Mathf.Clamp01((local.x - rect.xMin) / rect.width);
            }
            return new Controls(
                frame.Click == ReplayWatchPointer.Control.Exit,
                frame.Click == ReplayWatchPointer.Control.Play,
                frame.TimelineStarted,
                frame.TimelineEnded,
                ratio);
        }

        internal void SetInputAvailable(bool available) => _pointer?.SetAvailable(available);

        internal void Refresh(
            bool visible, bool ownsInput, string notice, double timeMs, double durationMs,
            bool timelineAvailable, bool playAvailable)
        {
            if (visible && _panel == null)
            {
                var topRight = new Vector2(1f, 1f);
                _panel = RuntimeCanvasUi.CreatePanel(_root.transform, new Vector2(168f, 54f),
                    new Vector2(-24f, -24f), new Color(0, 0, 0, .84f), topRight, topRight);
                _exit = RuntimeCanvasUi.CreateButton(_panel, "退出回放", new Vector2(152f, 38f),
                    new Vector2(8f, -8f), null);
                _expand = RuntimeCanvasUi.CreateButton(_panel, "打开进度条", new Vector2(152f, 38f),
                    new Vector2(8f, -62f), null);
                _pointer = new ReplayWatchPointer(Hit);
            }
            SetVisible(_panel, visible);
            _timelineAvailable = timelineAvailable;
            _playAvailable = playAvailable;
            SetInputAvailable(visible && ownsInput);
            if (visible && _expanded)
            {
                if (_timelinePanel == null)
                    CreateTimeline();
                UpdateTimeline(timeMs, durationMs);
            }
            SetVisible(_timelinePanel, visible && _expanded);
            if (_expand != null)
            {
                string label = _expanded ? "收起进度条" : "打开进度条";
                if (_expand.Label.text != label)
                    _expand.Label.text = label;
            }

            if (!string.IsNullOrEmpty(notice))
            {
                if (_notice == null)
                {
                    var bottom = new Vector2(.5f, 0);
                    _notice = RuntimeCanvasUi.CreatePanel(_root.transform, new Vector2(520f, 52f),
                        new Vector2(0f, 116f), new Color(0, 0, 0, .84f), bottom, bottom);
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
            var bottom = new Vector2(.5f, 0f);
            _timelinePanel = RuntimeCanvasUi.CreatePanel(_root.transform, new Vector2(920f, 72f),
                new Vector2(0f, 24f), new Color(0, 0, 0, .84f), bottom, bottom);
            _play = RuntimeCanvasUi.CreateButton(_timelinePanel, "播放", new Vector2(110f, 44f),
                new Vector2(12f, -14f), null);
            _timeline = RuntimeCanvasUi.CreatePanel(_timelinePanel, new Vector2(610f, 26f),
                new Vector2(140f, -24f), new Color(.16f, .16f, .16f, .96f));
            _fill = RuntimeCanvasUi.CreatePanel(_timeline, Vector2.zero, Vector2.zero,
                new Color(.59f, .73f, .95f, .95f));
            _fill.anchorMin = Vector2.zero;
            _fill.anchorMax = new Vector2(0f, 1f);
            _handle = RuntimeCanvasUi.CreatePanel(_timeline, new Vector2(6f, 26f), Vector2.zero,
                Color.white, new Vector2(0f, .5f), new Vector2(.5f, .5f));
            _time = RuntimeCanvasUi.CreateText(_timelinePanel, "", 16, new Vector2(155f, 52f),
                new Vector2(758f, -10f), TextAnchor.MiddleCenter);
        }

        private void UpdateTimeline(double timeMs, double durationMs)
        {
            double duration = Math.Max(0d, durationMs);
            float ratio = duration > 0d ? (float)Math.Clamp(timeMs / duration, 0d, 1d) : 0f;
            _fill.anchorMax = new Vector2(ratio, 1f);
            _handle.anchorMin = _handle.anchorMax = new Vector2(ratio, .5f);
            var color = _playAvailable ? Color.white : new Color(.62f, .62f, .62f, 1f);
            if (_play.Label.color != color)
                _play.Label.color = color;

            long time = (long)Math.Clamp(timeMs, 0d, duration);
            long total = (long)duration;
            if (_lastTimeMs != time || _lastDurationMs != total)
            {
                _lastTimeMs = time;
                _lastDurationMs = total;
                _time.text = FormatTime(time) + "\n" + FormatTime(total);
            }
        }

        private static string FormatTime(long milliseconds) =>
            FormattableString.Invariant(
                $"{milliseconds / 3600000:D2}:{milliseconds / 60000 % 60:D2}:{milliseconds / 1000 % 60:D2}:{milliseconds % 1000:D3}");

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
                if (_playAvailable && RuntimeCanvasUi.Contains(_play, position))
                    return ReplayWatchPointer.Control.Play;
                if (_timelineAvailable &&
                    RectTransformUtility.RectangleContainsScreenPoint(_timeline, position, null))
                    return ReplayWatchPointer.Control.Timeline;
            }
            return ReplayWatchPointer.Control.None;
        }

        private static void SetVisible(RectTransform panel, bool visible)
        {
            if (panel != null && panel.gameObject.activeSelf != visible)
                panel.gameObject.SetActive(visible);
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
