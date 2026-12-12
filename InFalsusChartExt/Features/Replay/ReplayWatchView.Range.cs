using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using Control = InFalsusChartExt.ReplayWatchPointer.Control;

namespace InFalsusChartExt
{
    internal sealed partial class ReplayWatchView
    {
        private RectTransform _rangeMenu, _rangeMarker, _rangeStartCursor, _rangeEndCursor, _practiceActions;
        private RuntimeCanvasUi.CanvasButton _rangeButton, _normal, _autoplay, _keepScroll, _rangeNameButton, _continueOriginal;
        private Text _practiceBounds;
        private long _shownA = -1, _shownB = -1, _shownPause = -1;
        private (RuntimeCanvasUi.CanvasButton Button, Control Control)[] _rangeButtons;
        private Text _rangeBounds, _rangeCurrent;
        private PlaybackRanges.ChartKey? _rangeChart;
        private PlaybackRanges.Entry[] _rangeEntries = Array.Empty<PlaybackRanges.Entry>();
        private bool _rangeOpen, _editingRangeName, _selectRangeName;
        private double _rangeDuration, _rangeA, _rangeB;
        private int _rangeRow;
        private string _rangeName = "", _rangeIssue;

        private void CreateRangeMenu()
        {
            _rangeButton = RuntimeCanvasUi.CreateButton(_timelinePanel, "区间", new Vector2(66, 38), Vector2.zero, null);
            _rangeButton.Rect.anchorMin = _rangeButton.Rect.anchorMax = new Vector2(.78f, 1f);
            _rangeButton.Rect.pivot = new Vector2(0, 1);
            _rangeButton.Rect.anchoredPosition = new Vector2(64, -37);

            _rangeMarker = RuntimeCanvasUi.CreatePanel(_timeline, Vector2.zero, Vector2.zero, new Color(.96f, .72f, .35f, .35f));
            _rangeMarker.offsetMin = _rangeMarker.offsetMax = Vector2.zero;
            _rangeMarker.SetSiblingIndex(_handle.GetSiblingIndex());
            SetVisible(_rangeMarker, false);
            _rangeStartCursor = RuntimeCanvasUi.CreatePanel(_timeline, new Vector2(14f, 11f), Vector2.zero,
                new Color(.92f, .18f, .20f, 1f), Vector2.zero, new Vector2(.5f, 1f));
            _rangeEndCursor = RuntimeCanvasUi.CreatePanel(_timeline, new Vector2(14f, 11f), Vector2.zero,
                new Color(.22f, .48f, .98f, 1f), Vector2.one, new Vector2(.5f, 0f));
            SetVisible(_rangeStartCursor, false);
            SetVisible(_rangeEndCursor, false);

            _rangeMenu = RuntimeCanvasUi.CreatePanel(_rangeButton.Rect, new Vector2(376, 164), new Vector2(44, 45),
                new Color(0, 0, 0, .94f), Vector2.zero, new Vector2(1f, 0f));
            RuntimeCanvasUi.CanvasButton Button(string label, float x, float y, float width) =>
                RuntimeCanvasUi.CreateButton(_rangeMenu, label, new Vector2(width, 34), new Vector2(x, y), null);
            _rangeNameButton = Button("区间名称", 8, -8, 275);
            _rangeButtons = new[]
            {
                (_rangeNameButton, Control.RangeName),
                (Button("保存", 291, -8, 77), Control.SaveRange),
                (Button("‹", 8, -82, 30), Control.PreviousRange),
                (Button("›", 198, -82, 30), Control.NextRange),
                (Button("读取", 236, -82, 58), Control.ReadRange),
                (Button("应用", 302, -82, 66), Control.ApplyRange),
                (Button("清除", 302, -121, 66), Control.ClearRange),
                (Button("重置谱面", 218, -121, 78), Control.ResetRange),
            };
            _rangeCurrent = RuntimeCanvasUi.CreateText(_rangeMenu, "", 15, new Vector2(152, 34), new Vector2(42, -82), TextAnchor.MiddleCenter);
            _rangeBounds = RuntimeCanvasUi.CreateText(_rangeMenu, "", 15, new Vector2(354, 30), new Vector2(10, -46));
            _rangeError = RuntimeCanvasUi.CreateText(_rangeMenu, "", 15, new Vector2(204, 35), new Vector2(10, -121));
            SetVisible(_rangeMenu, false);

            if (_practice)
            {
                _practiceActions = RuntimeCanvasUi.CreatePanel(_timelinePanel, new Vector2(668, 76), new Vector2(0, 86),
                    new Color(0f, 0f, 0f, .84f), new Vector2(.5f, 0f), new Vector2(.5f, 0f));
                _practiceBounds = RuntimeCanvasUi.CreateText(_practiceActions, "", 16, new Vector2(656, 26),
                    new Vector2(6, -3), TextAnchor.MiddleCenter);
                _normal = RuntimeCanvasUi.CreateButton(_practiceActions, "正常游玩", new Vector2(118, 34), new Vector2(6, -35), null);
                _autoplay = RuntimeCanvasUi.CreateButton(_practiceActions, "AutoPlay 关", new Vector2(126, 34), new Vector2(132, -35), null);
                _keepScroll = RuntimeCanvasUi.CreateButton(_practiceActions, "保持流速 开", new Vector2(136, 34),
                    new Vector2(266, -35), null);
                _continueOriginal = RuntimeCanvasUi.CreateButton(_practiceActions, "继续原局",
                    new Vector2(252, 34), new Vector2(410, -35), null);
                SetVisible(_continueOriginal.Rect, false);
                _practiceActions.SetAsFirstSibling();
            }
        }

        private void RefreshPracticeTimes(double? pausedMs)
        {
            long a = (long)_rangeA, b = (long)_rangeB;
            if (_shownA != a || _shownB != b)
            {
                _shownA = a;
                _shownB = b;
                _practiceBounds.text = "A  " + FormatTime(a) + "      B  " + FormatTime(b);
            }
            long pause = pausedMs is double ms ? (long)Math.Max(0d, ms) : -1;
            if (_shownPause == pause) return;
            _shownPause = pause;
            SetVisible(_continueOriginal.Rect, pause >= 0);
            if (pause >= 0) _continueOriginal.Label.text = "继续原局  " + FormatTime(pause);
        }

        private Text _rangeError;

        private void RefreshRange(PlaybackRanges.ChartKey? chart, double duration)
        {
            bool wasFull = _rangeA == 0d && _rangeB == _rangeDuration;
            _rangeDuration = duration;
            if (_rangeChart != chart)
            {
                _rangeChart = chart;
                _rangeEntries = Array.Empty<PlaybackRanges.Entry>();
                _rangeA = 0d;
                _rangeB = duration;
                _rangeName = "";
                CloseRange();
            }
            if (wasFull || DraftRange == null)
                (_rangeA, _rangeB) = (0d, duration);
            SetVisible(_rangeButton.Rect, chart.HasValue && duration > 0d);
            SetButtonAvailable(_rangeButton, _timelineAvailable);
            RefreshRangeMarkers();
        }

        private void RefreshRangeMarkers()
        {
            bool valid = DraftRange.HasValue;
            SetVisible(_rangeMarker, valid);
            if (valid)
            {
                var start = new Vector2((float)(_rangeA / _rangeDuration), 0);
                var end = new Vector2((float)(_rangeB / _rangeDuration), 1);
                if (_rangeMarker.anchorMin != start) _rangeMarker.anchorMin = start;
                if (_rangeMarker.anchorMax != end) _rangeMarker.anchorMax = end;
                var a = new Vector2(start.x, 1f);
                var b = new Vector2(end.x, 0f);
                if (_rangeStartCursor.anchorMin != a) _rangeStartCursor.anchorMin = _rangeStartCursor.anchorMax = a;
                if (_rangeEndCursor.anchorMin != b) _rangeEndCursor.anchorMin = _rangeEndCursor.anchorMax = b;
            }
            SetVisible(_rangeStartCursor, valid);
            SetVisible(_rangeEndCursor, valid);
        }

        private void RefreshRangeMenu()
        {
            string name = _rangeName.Length == 0 && !_editingRangeName ? "区间名称" : _rangeName;
            _rangeNameButton.Label.text = _editingRangeName && !_selectRangeName ? name + "|" : name;
            _rangeNameButton.Label.color = _editingRangeName ? new Color(.64f, .81f, 1f, 1f) : Color.white;
            _rangeBounds.text = "A  " + FormatTime((long)_rangeA) + "      B  " + FormatTime((long)_rangeB);
            _rangeCurrent.text = _rangeEntries.Length == 0 ? "无已存区间" : _rangeEntries[_rangeRow].Name;
            _rangeError.text = _rangeIssue ?? "";
            RefreshRangeMarkers();
        }

        private void ReadRangeEntries(string selected = null)
        {
            if (_rangeChart is not { } chart) return;
            try
            {
                _rangeEntries = PlaybackRanges.Shared.Read(chart);
                int row = Array.FindIndex(_rangeEntries, entry => string.Equals(entry.Name, selected, StringComparison.OrdinalIgnoreCase));
                _rangeRow = Math.Max(0, row);
            }
            catch (Exception error)
            {
                _rangeEntries = Array.Empty<PlaybackRanges.Entry>();
                _rangeRow = 0;
                ReportRangeFailure("无法读取已存区间。", error);
            }
        }

        private PlaybackRange? ReadRangeControls(ReplayWatchPointer.Frame frame)
        {
            if (frame.Click == Control.Range)
            {
                if (_rangeOpen) CloseRange();
                else
                {
                    CloseSpeed();
                    _rangeOpen = true;
                    ReadRangeEntries(_rangeName);
                    RefreshRangeMenu();
                    SetVisible(_rangeMenu, true);
                }
                return null;
            }
            if (!_rangeOpen) return null;
            if (frame.CancelEdit) { CloseRange(); return null; }
            if (frame.CommitEdit && _editingRangeName)
            {
                _editingRangeName = _selectRangeName = false;
                RefreshRangeMenu();
                return null;
            }
            if (frame.Click is < Control.RangeName or > Control.ResetRange) return null;
            _rangeIssue = null;
            var range = new PlaybackRange(_rangeA, _rangeB);
            switch (frame.Click)
            {
                case Control.RangeName:
                    _editingRangeName = _selectRangeName = true;
                    break;
                case Control.SaveRange:
                    SaveRange(range);
                    break;
                case Control.PreviousRange:
                    if (_rangeRow > 0) _rangeRow--;
                    break;
                case Control.NextRange:
                    if (_rangeRow < _rangeEntries.Length - 1) _rangeRow++;
                    break;
                case Control.ReadRange:
                    if (_rangeEntries.Length != 0)
                    {
                        var entry = _rangeEntries[_rangeRow];
                        if (entry.Range.Fits(_rangeDuration))
                        {
                            (_rangeA, _rangeB) = (entry.Range.StartMs, entry.Range.EndMs);
                            _rangeName = entry.Name;
                            _editingRangeName = _selectRangeName = false;
                        }
                        else
                            _rangeIssue = "此区间超出当前可播放时长。";
                    }
                    break;
                case Control.ApplyRange:
                    if (range.Fits(_rangeDuration))
                    {
                        RefreshRangeMarkers();
                        CloseRange();
                        return range;
                    }
                    _rangeIssue = "起点须早于终点。";
                    break;
                case Control.ClearRange:
                case Control.ResetRange:
                    (_rangeA, _rangeB) = (0d, _rangeDuration);
                    CloseRange();
                    RefreshRangeMarkers();
                    return null;
            }
            RefreshRangeMenu();
            return null;
        }

        private double MoveRangeCursor(Control cursor, double ratio)
        {
            double value = ratio * _rangeDuration;
            double minimum = Math.Min(1d, _rangeDuration);
            if (cursor == Control.RangeStart)
                value = _rangeA = Math.Clamp(value, 0d, Math.Max(0d, _rangeB - minimum));
            else
                value = _rangeB = Math.Clamp(value, Math.Min(_rangeDuration, _rangeA + minimum), _rangeDuration);
            if (_rangeOpen)
                RefreshRangeMenu();
            else
                RefreshRangeMarkers();
            return value / _rangeDuration;
        }

        private void SaveRange(PlaybackRange range)
        {
            _editingRangeName = _selectRangeName = false;
            if (_rangeChart is not { } chart || !range.Fits(_rangeDuration) || string.IsNullOrWhiteSpace(_rangeName))
            {
                _rangeIssue = "请填写名称并设置有效的 A/B。";
                return;
            }
            try
            {
                _rangeName = _rangeName.Trim();
                PlaybackRanges.Shared.Save(chart, _rangeName, range);
                _rangeIssue = "区间已保存";
                ReadRangeEntries(_rangeName);
            }
            catch (Exception error) { ReportRangeFailure("无法保存区间。", error); }
        }

        private void ReportRangeFailure(string message, Exception error)
        {
            _rangeIssue = message;
            ChartExtMod.Log.Warning("[Playback ranges] " + error.Message);
        }

        private void CloseRange()
        {
            _rangeOpen = _editingRangeName = _selectRangeName = false;
            _rangeIssue = null;
            SetVisible(_rangeMenu, false);
        }

        private void ReadRangeTextEvent()
        {
            if (!Application.isFocused) return;
            var key = Event.current;
            if (key == null || key.type != EventType.KeyDown) return;
            if (key.control || key.command)
            {
                if (key.keyCode == KeyCode.A)
                    _selectRangeName = true;
                else if (key.keyCode == KeyCode.V)
                {
                    var clip = GUIUtility.systemCopyBuffer;
                    var updated = _selectRangeName ? clip : _rangeName + clip;
                    if (updated != null && updated.Length <= 64 && updated.IndexOfAny(new[] { '\r', '\n', '\t' }) < 0)
                        _rangeName = updated;
                    _selectRangeName = false;
                }
                else return;
            }
            else if (key.keyCode == KeyCode.Backspace)
            {
                if (_selectRangeName) _rangeName = "";
                else if (_rangeName.Length > 0)
                {
                    int last = StringInfo.ParseCombiningCharacters(_rangeName)[^1];
                    _rangeName = _rangeName[..last];
                }
                _selectRangeName = false;
            }
            else
            {
                char ch = key.character;
                if (char.IsControl(ch)) return;
                if (_selectRangeName) _rangeName = "";
                _selectRangeName = false;
                if (_rangeName.Length < 64) _rangeName += ch;
            }
            RefreshRangeMenu();
            key.Use();
        }

        private Control HitRange(Vector2 position)
        {
            if (_timelineAvailable && RuntimeCanvasUi.Contains(_rangeButton, position)) return Control.Range;
            if (_practice && !_rangeOpen)
            {
                if (RuntimeCanvasUi.Contains(_continueOriginal, position)) return Control.ContinueOriginal;
                if (RuntimeCanvasUi.Contains(_normal, position)) return Control.NormalPlay;
                if (RuntimeCanvasUi.Contains(_keepScroll, position)) return Control.PracticeScroll;
                if (RuntimeCanvasUi.Contains(_autoplay, position)) return Control.PracticeAutoplay;
            }
            if (_rangeOpen)
            {
                foreach (var (button, control) in _rangeButtons)
                    if (RuntimeCanvasUi.Contains(button, position))
                        return control;
                if (RectTransformUtility.RectangleContainsScreenPoint(_rangeMenu, position, null))
                    return Control.MenuBackground;
            }
            if (_timelineAvailable && DraftRange.HasValue)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(_rangeStartCursor, position, null))
                    return Control.RangeStart;
                if (RectTransformUtility.RectangleContainsScreenPoint(_rangeEndCursor, position, null))
                    return Control.RangeEnd;
            }
            return Control.None;
        }
    }
}
