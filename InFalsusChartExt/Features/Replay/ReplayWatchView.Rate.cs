using System;
using System.Globalization;
using UnityEngine;

namespace InFalsusChartExt
{
    internal sealed partial class ReplayWatchView
    {
        private const decimal RateStep = .1m;
        private const decimal MinRate = .2m;
        private RuntimeCanvasUi.CanvasButton _speed, _speedText, _slower, _faster, _applySpeed;
        private RectTransform _speedMenu;
        private UnityEngine.UI.Text _speedError;
        private bool _speedOpen, _editingSpeed, _selectSpeed, _shownEditing, _shownSelection;
        private decimal _activeRate = 1m, _requestedRate = 1m;
        private string _speedDraft = "";
        private string _speedStatus, _speedHint, _shownDraft, _shownStatus;

        internal bool CapturesEscape => _speedOpen || _rangeOpen || _popup != ReplayWatchPointer.Control.None;
        private static string RateLabel(decimal value) => value.ToString("0.0###########################", CultureInfo.InvariantCulture);

        private void CreateSpeedMenu()
        {
            _speed = RuntimeCanvasUi.CreateButton(_timelinePanel, "1.0× ▲", new Vector2(112f, 38f), Vector2.zero, null);
            _speed.Rect.anchorMin = _speed.Rect.anchorMax = new Vector2(.78f, 1f);
            _speed.Rect.pivot = new Vector2(.5f, 1f);
            _speed.Rect.anchoredPosition = new Vector2(0f, -105f);
            _speedMenu = RuntimeCanvasUi.CreatePanel(_speed.Rect, new Vector2(282f, 101f), new Vector2(0f, 45f),
                new Color(0f, 0f, 0f, .94f), new Vector2(.5f, 0f), new Vector2(.5f, 0f));
            _slower = RuntimeCanvasUi.CreateButton(_speedMenu, "−", new Vector2(42f, 38f), new Vector2(8f, -8f), null);
            _speedText = RuntimeCanvasUi.CreateButton(_speedMenu, "", new Vector2(112f, 38f), new Vector2(58f, -8f), null);
            _faster = RuntimeCanvasUi.CreateButton(_speedMenu, "+", new Vector2(42f, 38f), new Vector2(178f, -8f), null);
            _applySpeed = RuntimeCanvasUi.CreateButton(_speedMenu, "确定", new Vector2(46f, 38f), new Vector2(228f, -8f), null);
            _speedError = RuntimeCanvasUi.CreateText(_speedMenu, "", 15, new Vector2(266f, 43f), new Vector2(8f, -49f));
            SetVisible(_speedMenu, false);
        }

        private void RefreshSpeed(decimal active, decimal requested)
        {
            if (_speed == null)
                return;
            if (active != _activeRate || requested != _requestedRate)
                _speed.Label.text = RateLabel(requested) + "× ▲";
            if (requested != _requestedRate && !_editingSpeed)
            {
                _speedDraft = RateLabel(requested);
                _speedStatus = null;
            }
            if (active != _activeRate || requested != _requestedRate || _speedHint == null)
                _speedHint = requested == active ? "最低 0.2×" : "待应用 " + RateLabel(requested) + "×";
            _activeRate = active;
            _requestedRate = requested;
            if (_speedOpen)
            {
                if (_shownDraft != _speedDraft || _shownEditing != _editingSpeed || _shownSelection != _selectSpeed)
                {
                    _shownDraft = _speedDraft;
                    _shownEditing = _editingSpeed;
                    _shownSelection = _selectSpeed;
                    _speedText.Label.text = _editingSpeed && !_selectSpeed ? _speedDraft + "|" : _speedDraft;
                    _speedText.Label.color = _editingSpeed ? new Color(.64f, .81f, 1f, 1f) : Color.white;
                }
                string status = _speedStatus ?? _speedHint;
                if (_shownStatus != status) _speedError.text = _shownStatus = status;
                SetButtonAvailable(_slower, requested > MinRate);
                SetButtonAvailable(_faster, requested < decimal.MaxValue && requested + Math.Min(.1m, decimal.MaxValue - requested) > requested);
            }
        }

        private decimal? ReadSpeedControls(ReplayWatchPointer.Frame frame)
        {
            switch (frame.Click)
            {
                case ReplayWatchPointer.Control.Speed:
                    if (_speedOpen) CloseSpeed();
                    else
                    {
                        CloseRange();
                        _speedOpen = true;
                        _speedDraft = RateLabel(_requestedRate);
                        SetVisible(_speedMenu, true);
                    }
                    return null;
                case ReplayWatchPointer.Control.SpeedOutside:
                    CloseSpeed();
                    return null;
                case ReplayWatchPointer.Control.SpeedText:
                    _editingSpeed = _selectSpeed = true;
                    return null;
                case ReplayWatchPointer.Control.Slower:
                    return ApplyRate(Math.Max(MinRate, _requestedRate - RateStep));
                case ReplayWatchPointer.Control.Faster:
                    return _requestedRate == decimal.MaxValue ? null : ApplyRate(_requestedRate + RateStep);
                case ReplayWatchPointer.Control.ApplySpeed:
                    return ReadSpeedDraft();
            }
            if (!_speedOpen) return null;
            if (frame.CancelEdit) CloseSpeed();
            if (frame.CommitEdit) return ReadSpeedDraft();
            return null;
        }

        private decimal? ReadSpeedDraft()
        {
            if (!decimal.TryParse(_speedDraft, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value) ||
                value < MinRate)
            {
                _speedStatus = "请输入不小于 0.2 的有效倍率";
                return null;
            }
            return ApplyRate(value);
        }

        private decimal ApplyRate(decimal value)
        {
            _editingSpeed = _selectSpeed = false;
            _speedStatus = null;
            _speedDraft = RateLabel(value);
            return value;
        }

        internal void ReadSpeedTextEvent()
        {
            if (_rangeOpen && _editingRangeName)
            {
                ReadRangeTextEvent();
                return;
            }
            if (!_speedOpen || !_editingSpeed || !Application.isFocused) return;
            var key = Event.current;
            if (key == null || key.type != EventType.KeyDown) return;
            if (key.control || key.command)
            {
                if (key.keyCode == KeyCode.A) { _selectSpeed = true; key.Use(); }
                else if (key.keyCode == KeyCode.V)
                {
                    var clipboard = GUIUtility.systemCopyBuffer?.Trim();
                    if (clipboard is { Length: > 0 and <= 31 })
                        _speedDraft = clipboard.Replace(',', '.');
                    _selectSpeed = false;
                    key.Use();
                }
                return;
            }
            if (key.keyCode == KeyCode.Backspace)
            {
                if (_selectSpeed) _speedDraft = "";
                else if (_speedDraft.Length != 0) _speedDraft = _speedDraft[..^1];
                _selectSpeed = false;
                key.Use();
                return;
            }
            char character = key.character;
            if (character is >= '0' and <= '9' or '.' or ',')
            {
                if (_selectSpeed) _speedDraft = "";
                _selectSpeed = false;
                if (_speedDraft.Length < 31) _speedDraft += character == ',' ? '.' : character;
                _speedStatus = null;
                key.Use();
            }
        }

        internal void CancelSpeedMenu()
        {
            CloseSpeed();
            CloseRange();
            ClosePopup();
        }

        private void CloseSpeed()
        {
            _speedOpen = _editingSpeed = _selectSpeed = false;
            _speedStatus = null;
            SetVisible(_speedMenu, false);
        }

        private ReplayWatchPointer.Control HitSpeed(Vector2 position)
        {
            if (RuntimeCanvasUi.Contains(_speed, position)) return ReplayWatchPointer.Control.Speed;
            if (!_speedOpen) return ReplayWatchPointer.Control.None;
            if (RuntimeCanvasUi.Contains(_slower, position)) return ReplayWatchPointer.Control.Slower;
            if (RuntimeCanvasUi.Contains(_faster, position)) return ReplayWatchPointer.Control.Faster;
            if (RuntimeCanvasUi.Contains(_speedText, position)) return ReplayWatchPointer.Control.SpeedText;
            if (RuntimeCanvasUi.Contains(_applySpeed, position)) return ReplayWatchPointer.Control.ApplySpeed;
            return RectTransformUtility.RectangleContainsScreenPoint(_speedMenu, position, null)
                ? ReplayWatchPointer.Control.MenuBackground : ReplayWatchPointer.Control.SpeedOutside;
        }
    }
}
