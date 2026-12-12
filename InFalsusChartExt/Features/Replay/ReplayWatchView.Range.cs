using System;
using System.Globalization;
using Il2CppInterop.Runtime;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
            _rangeButton = RuntimeCanvasUi.CreateButton(_timelinePanel, "预设", new Vector2(76, 38), Vector2.zero, null);
            _rangeButton.Rect.anchorMin = _rangeButton.Rect.anchorMax = new Vector2(.78f, 1f);
            _rangeButton.Rect.anchoredPosition = new Vector2(64, -105);
            _rangeMarker = RuntimeCanvasUi.CreatePanel(_timeline, Vector2.zero, Vector2.zero, new Color(.32f,.67f,.94f,.35f));
            _rangeMarker.offsetMin = _rangeMarker.offsetMax = Vector2.zero;
            _rangeMarker.SetSiblingIndex(_handle.GetSiblingIndex());
            RectTransform Marker(bool start)
            {
                var holder = RuntimeCanvasUi.CreatePanel(_timeline, new Vector2(46, 32), Vector2.zero,
                    Color.clear, start ? Vector2.up : Vector2.right, new Vector2(.5f, start ? 0 : 1));
                var color = start ? new Color(.89f,.18f,.26f) : new Color(.13f,.43f,.95f);
                var tab = RuntimeCanvasUi.CreatePanel(holder, new Vector2(34, 23), new Vector2(6, start ? -1 : -8), color);
                var tip = RuntimeCanvasUi.CreatePanel(holder, new Vector2(10,10), new Vector2(0, start ? -24 : -8),
                    color, new Vector2(.5f, 1f), new Vector2(.5f,.5f));
                tip.localRotation = Quaternion.Euler(0, 0, 45);
                RuntimeCanvasUi.CreateText(tab, start ? "A" : "B", 16, new Vector2(34,23), Vector2.zero, TextAnchor.MiddleCenter);
                return holder;
            }
            _rangeStartCursor = Marker(true);
            _rangeEndCursor = Marker(false);
            _rangeMenu = RuntimeCanvasUi.CreatePanel(_rangeButton.Rect, new Vector2(480, 192), new Vector2(76, 46),
                new Color(.035f,.043f,.062f,.99f), Vector2.zero, new Vector2(1,0));
            RuntimeCanvasUi.CanvasButton Button(string label, float x, float y, float width) =>
                RuntimeCanvasUi.CreateButton(_rangeMenu, label, new Vector2(width,34), new Vector2(x,y), null);
            _rangeNameButton = Button("预设名称",12,-12,340);
            _rangeButtons = new[]
            {
                (_rangeNameButton, Control.RangeName),
                (Button("保存预设",360,-12,108), Control.SaveRange),
                (Button("‹",12,-92,40), Control.PreviousRange),
                (Button("›",310,-92,40), Control.NextRange),
                (Button("载入预设",360,-92,108), Control.ReadRange)
            };
            _rangeCurrent = RuntimeCanvasUi.CreateText(_rangeMenu, "", 16, new Vector2(248,34), new Vector2(56,-92), TextAnchor.MiddleCenter);
            _rangeBounds = RuntimeCanvasUi.CreateText(_rangeMenu, "", 15, new Vector2(456,34), new Vector2(12,-49));
            _rangeError = RuntimeCanvasUi.CreateText(_rangeMenu, "", 15, new Vector2(456,54), new Vector2(12,-130));
            try
            {
                // The single-name factory is an unstripped stub in both loaders.
                _nameFont = new Font();
                _nameFont.fontNames = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStringArray(
                    new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "SimSun", "Arial" });
                if (!_nameFont.HasCharacter('谱') || !_nameFont.HasCharacter('练'))
                    throw new InvalidOperationException("Missing CJK glyphs.");
            }
            catch (Exception e)
            {
                if (_nameFont != null) UnityEngine.Object.Destroy(_nameFont);
                _nameFont = null;
                _fontNotice = "未能载入中文字体，保留默认字体。";
                ChartExtMod.Log.Warning("[Preset font] " + e.Message);
            }
            foreach (var text in new[] { _rangeNameButton.Label, _rangeCurrent, _rangeBounds, _rangeError })
            {
                text.supportRichText = false;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 10;
                text.resizeTextMaxSize = 16;
                if (_nameFont != null) text.font = _nameFont;
            }
            SetVisible(_rangeMenu,false);
            _practiceActions = RuntimeCanvasUi.CreatePanel(_settings.Rect, new Vector2(190,_practice ? 226 : 58),
                new Vector2(0,46), new Color(.035f,.043f,.062f,.99f), Vector2.right, Vector2.right);
            RuntimeCanvasUi.CanvasButton Option(string text, int row) =>
                RuntimeCanvasUi.CreateButton(_practiceActions, text, new Vector2(170,36), new Vector2(10,-10-row*42), null);
            _reset = Option("重置谱面",0);
            if (_practice)
            {
                _autoplay = Option("AutoPlay 关",1);
                _keepScroll = Option("保持流速 开",2);
                _mirrorButton = Option("镜像  关",3);
                _normal = Option("正常游玩",4);
                _loopButton = RuntimeCanvasUi.CreateButton(_timelinePanel, "循环  关", new Vector2(100,38), new Vector2(954,-105), null);
                _continueOriginal = RuntimeCanvasUi.CreateButton(_timelinePanel, "继续原局", new Vector2(214,38), new Vector2(134,-105), null);
                SetVisible(_continueOriginal.Rect, false);
            }
            _practiceBounds = RuntimeCanvasUi.CreateText(_timelinePanel, "", 15, new Vector2(376,24),
                new Vector2(0,28), TextAnchor.MiddleCenter);
            var bounds = _practiceBounds.GetComponent<RectTransform>();
            bounds.anchorMin = bounds.anchorMax = bounds.pivot = new Vector2(.5f,1);
            var strip = RuntimeCanvasUi.CreatePanel(_timelinePanel, new Vector2(376,28), new Vector2(0,30),
                new Color(.02f,.025f,.048f,.86f),new Vector2(.5f,1),new Vector2(.5f,1));
            strip.SetAsFirstSibling();
            bounds.SetSiblingIndex(1);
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
            if (!_practice) return;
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
                _target = Control.Timeline;
                _rangeName = "";
                CloseRange();
            }
            if (wasFull || DraftRange == null)
                (_rangeA, _rangeB) = (0d, duration);
            SetVisible(_rangeButton.Rect, chart.HasValue && duration > 0d);
            SetButtonAvailable(_rangeButton, _timelineAvailable);
            RefreshRangeMarkers();
            if (!_practice) RefreshPracticeTimes(null);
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
            string name = _rangeName.Length == 0 && !_editingRangeName ? "预设名称" : _rangeName;
            _rangeNameButton.Label.text = _editingRangeName && (!_selectRangeName || _composition.Length > 0)
                ? (_selectRangeName ? "" : name) + _composition + "|" : name;
            _rangeNameButton.Label.color = _editingRangeName ? new Color(.64f,.81f,1f,1f) : Color.white;
            _rangeBounds.text = "当前   " + Describe(new PlaybackRange(_rangeA,_rangeB), _requestedRate);
            var row = _rangeEntries.Length == 0 ? (PlaybackRanges.Entry?)null : _rangeEntries[_rangeRow];
            _rangeCurrent.text = row?.Name ?? "暂无预设";
            _rangeError.text = _rangeIssue ?? (row is { } item ? "已存   " + Describe(item.Range,item.Rate) : "");
            RefreshRangeMarkers();
        }

        private static string Describe(PlaybackRange range, decimal rate) =>
            FormatTime((long)range.StartMs) + "  —  " + FormatTime((long)range.EndMs) + "   " + RateLabel(rate) + "×";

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
                ReportRangeFailure("无法读取已存预设。", error);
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
                    _rangeIssue = _fontNotice;
                    ReadRangeEntries(_rangeName);
                    RefreshRangeMenu();
                    SetVisible(_rangeMenu, true);
                }
                return null;
            }
            if (frame.Click == Control.ResetRange)
            {
                _rangeA = 0;
                _rangeB = _rangeDuration;
                _target = Control.Timeline;
                RefreshRangeMarkers();
                return null;
            }
            if (!_rangeOpen) return null;
            if (frame.Click == Control.Outside) { CloseRange(); return null; }
            if (frame.CancelEdit) { CloseRange(); return null; }
            if (frame.CommitEdit && _editingRangeName)
            {
                EndNameEdit();
                RefreshRangeMenu();
                return null;
            }
            if (frame.Click is < Control.RangeName or > Control.ResetRange) return null;
            _rangeIssue = null;
            var range = new PlaybackRange(_rangeA, _rangeB);
            if (frame.Click != Control.RangeName) EndNameEdit();
            switch (frame.Click)
            {
                case Control.RangeName:
                    BeginNameEdit();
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
                            _presetRate = entry.Rate;
                            _target = Control.Timeline;
                            RefreshRangeMarkers();
                            CloseRange();
                            return entry.Range;
                        }
                        else
                            _rangeIssue = "此区间超出当前可播放时长。";
                    }
                    break;
            }
            RefreshRangeMenu();
            return null;
        }

        private double MoveRangeCursor(Control cursor, double ratio) =>
            SetBoundary(cursor, Math.Round(ratio * _rangeDuration)) / _rangeDuration;

        private double SetBoundary(Control cursor, double value)
        {
            double minimum = Math.Min(1d, _rangeDuration);
            if (cursor == Control.RangeStart)
                value = _rangeA = Math.Clamp(value, 0d, Math.Max(0d, _rangeB - minimum));
            else
                value = _rangeB = Math.Clamp(value, Math.Min(_rangeDuration, _rangeA + minimum), _rangeDuration);
            if (_rangeOpen)
                RefreshRangeMenu();
            else
                RefreshRangeMarkers();
            return value;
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
                PlaybackRanges.Shared.Save(chart, _rangeName, range, _requestedRate);
                _rangeIssue = "预设已保存";
                ReadRangeEntries(_rangeName);
            }
            catch (Exception error) { ReportRangeFailure("无法保存预设。", error); }
        }

        private void ReportRangeFailure(string message, Exception error)
        {
            _rangeIssue = message;
            ChartExtMod.Log.Warning("[Playback ranges] " + error.Message);
        }

        private void CloseRange()
        {
            EndNameEdit();
            _rangeOpen = false;
            _rangeIssue = null;
            SetVisible(_rangeMenu, false);
        }

        private Keyboard _keyboard;
        private Font _nameFont;
        private string _fontNotice;
        private IMECompositionMode? _previousMode;
        private bool _imeLogged, _imeReadBack;
        private int _imeStart;

        private void TraceIme(string stage)
        {
            try
            {
                ChartExtMod.Log.Msg($"[Preset IME] {stage} mode={UnityEngine.Input.imeCompositionMode} selected={Keyboard.current?.imeSelected?.isPressed}");
            }
            catch (Exception e) { ChartExtMod.Log.Warning("[Preset IME] " + e.Message); }
        }

        private void FirstInput(bool composition)
        {
            if (_imeLogged) return;
            _imeLogged = true;
            TraceIme(composition ? "composition" : "direct");
        }

        private Il2CppSystem.Action<char> _typed;
        private Il2CppSystem.Action<IMECompositionString> _compose;
        private string _composition = "", _beforeName;
        private bool _previousIme, _dirtyName;
        private int _imeFrame = -1;
        private char _surrogate;

        private void BeginNameEdit()
        {
            EndNameEdit();
            _beforeName = _rangeName;
            _editingRangeName = _selectRangeName = true;
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                _rangeIssue = "键盘不可用，可粘贴名称。";
                return;
            }
            try
            {
                _imeLogged = _imeReadBack = false;
                _imeStart = Time.frameCount;
                _previousIme = keyboard.imeSelected?.isPressed == true;
                _keyboard = keyboard;
                _typed = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<char>>(new Action<char>(AcceptText));
                _compose = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<IMECompositionString>>(
                    new Action<IMECompositionString>(Compose));
                keyboard.add_onTextInput(_typed);
                keyboard.add_onIMECompositionChange(_compose);
                _previousMode = UnityEngine.Input.imeCompositionMode;
                keyboard.SetIMEEnabled(true);
                UnityEngine.Input.imeCompositionMode = IMECompositionMode.On;
                TraceIme("begin previous=" + _previousMode);
            }
            catch (Exception e)
            {
                EndNameEdit();
                _editingRangeName = _selectRangeName = true;
                ReportRangeFailure("输入法不可用，可粘贴名称。", e);
                return;
            }
            TryPositionCandidates();
        }

        private void TryPositionCandidates()
        {
            try { PositionCandidates(); }
            catch (Exception e) { ReportRangeFailure("输入法定位失败，可粘贴名称。", e); }
        }

        private void PositionCandidates()
        {
            if (_keyboard == null) return;
            var rect = _rangeNameButton.Rect;
            float width = rect.rect.width;
            float x = Math.Min(width - 4f, (width + _rangeNameButton.Label.preferredWidth) * .5f);
            var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(new Vector3(x,-34,0)));
            _keyboard.SetIMECursorPosition(new Vector2(point.x, Screen.height - point.y));
        }

        private void Compose(IMECompositionString composition)
        {
            if (!_editingRangeName || !Application.isFocused) return;
            if (composition.Count != 0) FirstInput(true);
            _composition = composition.Count == 0 ? "" : composition.ToString();

            _imeFrame = Time.frameCount;
            _dirtyName = true;
        }

        private void AcceptText(char ch)
        {
            if (!_editingRangeName || !Application.isFocused || char.IsControl(ch) ||
                _keyboard?.ctrlKey?.isPressed == true) return;
            FirstInput(_composition.Length > 0);
            if (char.IsHighSurrogate(ch)) { _surrogate = ch; return; }
            if (char.IsLowSurrogate(ch) && _surrogate == 0) return;
            string part = char.IsLowSurrogate(ch) ? new string(new[] { _surrogate, ch }) : ch.ToString();
            _surrogate = (char)0;
            if (_selectRangeName) _rangeName = "";
            _selectRangeName = false;
            if (_rangeName.Length + part.Length <= 64) _rangeName += part;
            if (_composition.Length != 0) _imeFrame = Time.frameCount;
            _dirtyName = true;
        }

        private ReplayWatchPointer.Frame FilterNameKeys(ReplayWatchPointer.Frame frame)
        {
            if (_keyboard != null && Keyboard.current?.Pointer != _keyboard.Pointer)
            {
                EndNameEdit();
                RefreshRangeMenu();
                return default;
            }
            if (_keyboard != null && !_imeReadBack && Time.frameCount != _imeStart)
            {
                _imeReadBack = true;
                try
                {
                    TraceIme("readback");
                    if (UnityEngine.Input.imeCompositionMode != IMECompositionMode.On)
                        UnityEngine.Input.imeCompositionMode = IMECompositionMode.On;
                }
                catch (Exception e) { ReportRangeFailure("输入法模式不可用，可粘贴名称。", e); }
                TryPositionCandidates();
            }
            if (_dirtyName)
            {
                _dirtyName = false;
                RefreshRangeMenu();
                TryPositionCandidates();
            }
            if (_composition.Length > 0 || _imeFrame == Time.frameCount)
                return frame with { TogglePlayback = false, CommitEdit = false, CancelEdit = false };
            if (frame.CancelEdit)
            {
                _rangeName = _beforeName;
                EndNameEdit();
                RefreshRangeMenu();
                return default;
            }
            return frame with { TogglePlayback = false };
        }

        private void EndNameEdit()
        {
            var keyboard = _keyboard;
            _keyboard = null;
            _editingRangeName = _selectRangeName = _dirtyName = false;
            _composition = "";
            _surrogate = (char)0;
            if (keyboard == null) return;
            try { if (_typed != null) keyboard.remove_onTextInput(_typed); }
            catch (Exception e) { ChartExtMod.Log.Warning("[Preset] " + e.Message); }
            try { if (_compose != null) keyboard.remove_onIMECompositionChange(_compose); }
            catch (Exception e) { ChartExtMod.Log.Warning("[Preset] " + e.Message); }
            try { keyboard.SetIMEEnabled(_previousIme); }
            catch (Exception e) { ChartExtMod.Log.Warning("[Preset] " + e.Message); }
            try
            {
                if (_previousMode.HasValue && UnityEngine.Input.imeCompositionMode == IMECompositionMode.On)
                    UnityEngine.Input.imeCompositionMode = _previousMode.Value;
            }
            catch (Exception e) { ChartExtMod.Log.Warning("[Preset IME] restore: " + e.Message); }
            _previousMode = null;
            TraceIme("end");
            _typed = null;
            _compose = null;
        }

        private void ReadRangeTextEvent()
        {
            if (!Application.isFocused) return;
            var key = Event.current;
            if (key == null || key.type != EventType.KeyDown) return;
            if (_composition.Length > 0 || _imeFrame == Time.frameCount) return;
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
                if (_keyboard != null) return;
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
            if (_practice && !_rangeOpen && RuntimeCanvasUi.Contains(_continueOriginal, position))
                return Control.ContinueOriginal;
            if (_rangeOpen)
            {
                foreach (var (button, control) in _rangeButtons)
                    if (RuntimeCanvasUi.Contains(button, position))
                        return control;
                if (RectTransformUtility.RectangleContainsScreenPoint(_rangeMenu, position, null))
                    return Control.MenuBackground;
                return Control.Outside;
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
