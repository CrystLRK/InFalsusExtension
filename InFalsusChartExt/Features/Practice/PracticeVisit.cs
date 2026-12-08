using System;
using System.Collections.Generic;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>One practice window and its private chart, input, and playback.</summary>
    internal sealed class PracticeVisit : IIndependentChartVisit
    {
        private enum Mode { Setup, Playing, Paused, Finished }
        // Same private-stream DSP path used to measure 640 frames with the installed mixer.
        private const int PitchLatencyFrames = 640;

        private sealed class Attempt(PracticeGroundInput ground, PracticeSkyInput sky, PracticeField field)
        {
            internal readonly PracticeGroundInput Ground = ground;
            internal readonly PracticeSkyInput Sky = sky;
            internal readonly PracticeField Field = field;
        }

        private readonly PracticeSelectionLease _lease;
        private readonly PracticeChartRun _run;
        private readonly PracticeDeviceInput _input;
        private readonly IntPtr _system;
        private readonly PracticeSkyPalette _skyPalette;
        private readonly List<PracticeGroundInput.GroundResult> _results = new();
        private readonly List<PracticeSkyInput.SkyResult> _skyResults = new();
        private Attempt _attempt;
        private Mode _mode;
        private double _start;
        private double _end;
        private double _seek;
        private double _rate = 1;
        private double _time;
        private uint _held;
        private PracticeDeviceInput.Pointer _pointer;
        private string _clock = "0:00.0";
        private int _clockTenths = int.MinValue;
        private string _feedback;
        private double _lastFeedback;
        private string _error;
        private PracticeSession.SeekDrag _seekDrag;
        private int _pointerControl;
        private int _cancelledControl;
        private double _liveSeek;

        internal PracticeVisit(PracticeSelectionLease lease, PracticeChartRun run,
            PracticeDeviceInput input, IntPtr system)
        {
            _lease = lease;
            _run = run;
            _input = input;
            _system = system;
            _time = _seek = _start = run.StartMs;
            _end = run.EndMs;
            _skyPalette = new PracticeSkyPalette();
        }

        public bool Tick()
        {
            if (!_lease.IsCurrent)
                return false;
            _lease.MaintainPreviewPause();
            _skyPalette.Poll();
            if (_mode != Mode.Playing)
                return true;

            bool focused = Application.isFocused;
            var (pressed, held, released) = focused ? _input.ReadLanes() : default;
            uint previousHeld = _held;
            _held = held;
            if (_run.Session.TryTickPlayback(out double now, out bool finished))
            {
                UpdateClock(now);
                _results.Clear();
                _attempt.Ground.TryAdvance(now, finished ? 0u : pressed,
                    finished ? previousHeld : held, finished ? 0u : released, _results);
                foreach (var result in _results)
                {
                    if (result.RetireVisual)
                        _attempt.Field.Settle(result.Id);
                    ShowFeedback(result.Judgment, now);
                }
                _pointer = finished ? _pointer with { Action = false } :
                    focused ? PracticeDeviceInput.ReadPointer(FieldBounds()) : default;
                if (_seekDrag != null)
                    _pointer = _pointer with { Action = false };
                _skyResults.Clear();
                _attempt.Sky.Advance(now, Time.unscaledTimeAsDouble * 1000, _pointer, _skyResults);
                foreach (var result in _skyResults)
                {
                    if (result.RetireVisual)
                        _attempt.Field.Settle(result.Id);
                    ShowFeedback(result.Grade, now);
                }

                if (finished)
                {
                    CancelPointer();
                    _seek = _start;
                    _held = 0;
                    _pointer = default;
                    _mode = Mode.Finished;
                    return true;
                }
            }

            if (!focused || PracticeDeviceInput.PausePressed)
                Pause();
            return true;
        }

        public void OnFocusLost()
        {
            CancelPointer();
            if (_mode == Mode.Playing)
                Pause();
        }

        private void Pause()
        {
            CancelPointer();
            if (_run.Session.TrySuspendPlayback())
            {
                _mode = Mode.Paused;
                _held = 0;
                _pointer = default;
                _attempt.Sky.ResetPointer();
            }
        }

        private void Resume()
        {
            _error = null;
            if (_run.Session.TryResumePlayback(out _error))
                _mode = Mode.Playing;
        }

        private void Start(double at)
        {
            CancelPointer();
            var range = new PracticeSelection(_start, _end, at, _rate);
            if (_run.Session.TryRequestRestart(range, out var restart))
                Commit(restart);
        }

        private void Commit(PracticeSession.Restart restart)
        {
            Attempt prepared = null;
            _error = null;
            if (!_run.TryCommitPrepared(restart, _system, PitchLatencyFrames, chart =>
                prepared = new Attempt(new PracticeGroundInput(chart, restart.Selection),
                    new PracticeSkyInput(chart, restart.Selection),
                    new PracticeField(chart, restart.Selection, _skyPalette)), out _error))
            {
                _run.Session.TryCancel(restart);
                return;
            }
            _attempt = prepared;
            _mode = Mode.Playing;
            _pointer = default;
            UpdateClock(restart.Selection.SeekTimeMs);
            _feedback = null;
        }

        public bool Draw()
        {
            if (_cancelledControl != 0 && GUIUtility.hotControl == _cancelledControl)
                GUIUtility.hotControl = 0;
            _cancelledControl = 0;

            Rect screen = new(0, 0, Screen.width, Screen.height);
            Rect field = FieldBounds();
            if (Event.current.type == EventType.Repaint)
            {
                PracticeField.DrawRect(screen, new Color(.018f, .030f, .049f));
                _attempt?.Field.Draw(field, _time, _held, _pointer, _attempt.Ground, _attempt.Sky);
            }
            GUI.Label(new Rect(22, 18, 230, 28), "PRACTICE  /  " + _clock);
            if (GUI.Button(new Rect(screen.width - 128, 16, 106, 34), "Exit practice"))
                return false;

            if (_mode == Mode.Playing)
            {
                if (_feedback != null && _time - _lastFeedback < 550)
                    GUI.Label(new Rect(field.center.x - 42, field.y + field.height * .55f, 100, 26), _feedback);
                DrawTransport(field, screen.height);
            }
            else
                DrawMenu(screen);
            return true;
        }

        private static Rect FieldBounds()
        {
            float width = Mathf.Min(Screen.width * .88f, Screen.height * .95f);
            return new Rect((Screen.width - width) * .5f, 68f, width, Mathf.Max(1f, Screen.height - 150f));
        }

        private void DrawTransport(Rect field, float height)
        {
            if (GUI.Button(new Rect(field.x, height - 58, 95, 32), "Pause"))
                Pause();

            var selection = _run.Session.Active.Selection;
            var rect = new Rect(field.x + 113, height - 56, Math.Max(1f, field.width - 113), 28);
            double value = _seekDrag == null ? _time : _liveSeek;
            bool released = Slider(rect, ref value, selection.RangeStartMs,
                Math.BitDecrement(selection.RangeEndMs), 0);
            if (_pointerControl != 0 || released)
            {
                _seekDrag ??= _run.Session.BeginSeekDrag(value);
                _liveSeek = value;
                _run.Session.TryPreviewSeek(_seekDrag, value);
            }
            if (released)
            {
                if (_run.Session.TryReleaseSeek(_seekDrag, out var restart))
                    Commit(restart);
                _seekDrag = null;
            }
            if (_error != null)
                GUI.Label(new Rect(field.x, height - 29, field.width, 22), _error);
        }

        private void DrawMenu(Rect screen)
        {
            float width = Mathf.Min(510, screen.width - 24);
            var panel = new Rect((screen.width - width) * .5f, (screen.height - 338) * .5f, width, 338);
            PracticeField.DrawRect(panel, new Color(.067f, .105f, .16f, 1));
            GUI.Label(new Rect(panel.x + 18, panel.y + 13, panel.width - 36, 27),
                _mode == Mode.Finished ? "Range complete" : _mode == Mode.Paused ? "Paused" : "Choose a range");
            double gap = Math.Min(1, _run.EndMs - _run.StartMs);
            DrawRow(panel, 48, "A   " + FormatTime(_start), ref _start, _run.StartMs, _end - gap);
            DrawRow(panel, 93, "B   " + FormatTime(_end), ref _end, _start + gap, _run.EndMs);
            _seek = Math.Clamp(_seek, _start, Math.Max(_start, Math.BitDecrement(_end)));
            DrawRow(panel, 138, "Start   " + FormatTime(_seek), ref _seek, _start, Math.BitDecrement(_end));
            DrawRow(panel, 183, "Speed   " + _rate.ToString("0.00") + "×", ref _rate,
                PracticeSession.MinimumPlaybackRate, PracticeSession.MaximumPlaybackRate, .05);

            float y = panel.y + 246;
            if (GUI.Button(new Rect(panel.x + 18, y, 128, 34), "Play from start"))
                Start(_seek);
            if (_mode != Mode.Setup && GUI.Button(new Rect(panel.x + 156, y, 100, 34), "Retry A"))
                Start(_start);
            if (_mode == Mode.Paused && _run.Session.Active.Selection ==
                new PracticeSelection(_start, _end, _seek, _rate) &&
                GUI.Button(new Rect(panel.x + 266, y, 104, 34), "Resume"))
                Resume();
            GUI.Label(new Rect(panel.x + 18, panel.y + 287, panel.width - 36, 45),
                _error ?? "Use your game keys and move the pointer for SkyArea and Flick. Esc pauses.");
        }

        private void DrawRow(Rect panel, float y, string label, ref double value, double min, double max, double step = 0)
        {
            GUI.Label(new Rect(panel.x + 18, panel.y + y, panel.width - 36, 22), label);
            Slider(new Rect(panel.x + 20, panel.y + y + 22, panel.width - 40, 17), ref value, min, max, step);
        }

        private bool Slider(Rect rect, ref double value, double min, double max, double step)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive, rect);
            Event current = Event.current;
            EventType type = current.GetTypeForControl(id);
            Rect bar = new(rect.x, rect.center.y - 2f, rect.width, 4);
            if (type == EventType.Repaint)
            {
                PracticeField.DrawRect(bar, new Color(.20f, .27f, .36f));
                float fraction = max > min ? Mathf.Clamp01((float)((value - min) / (max - min))) : 0f;
                PracticeField.DrawRect(new Rect(bar.x, bar.y, bar.width * fraction, bar.height),
                    new Color(.25f, .76f, .95f));
                PracticeField.DrawRect(new Rect(bar.x + bar.width * fraction - 3, bar.y - 4, 6, 12),
                    new Color(.84f, .94f, 1f));
            }
            if (max <= min || !Application.isFocused)
                return false;
            if (type == EventType.MouseDown && current.button == 0 && rect.Contains(current.mousePosition))
            {
                GUIUtility.hotControl = id;
                _pointerControl = id;
            }
            if (_pointerControl != id || GUIUtility.hotControl != id ||
                type is not (EventType.MouseDown or EventType.MouseDrag or EventType.MouseUp))
                return false;

            value = min + Mathf.Clamp01((current.mousePosition.x - rect.x) / rect.width) * (max - min);
            if (step > 0)
                value = Math.Clamp(Math.Round(value / step) * step, min, max);
            bool released = type == EventType.MouseUp && current.button == 0;
            if (released)
            {
                _pointerControl = 0;
                GUIUtility.hotControl = 0;
            }
            current.Use();
            return released;
        }

        private void UpdateClock(double now)
        {
            _time = now;
            int tenths = (int)(now / 100);
            if (tenths != _clockTenths)
            {
                _clockTenths = tenths;
                _clock = FormatTime(now);
            }
        }

        private static string FormatTime(double milliseconds)
        {
            double seconds = Math.Abs(milliseconds) / 1000;
            return (milliseconds < 0 ? "-" : "") + ((int)(seconds / 60)) + ":" + (seconds % 60).ToString("00.0");
        }

        private static string Feedback(PracticeGroundTap.Judgment judgment) => judgment switch
        {
            PracticeGroundTap.Judgment.Shiny => "SHINY",
            PracticeGroundTap.Judgment.ExactEarly => "EXACT · EARLY",
            PracticeGroundTap.Judgment.ExactLate => "EXACT · LATE",
            PracticeGroundTap.Judgment.NearEarly => "NEAR · EARLY",
            PracticeGroundTap.Judgment.NearLate => "NEAR · LATE",
            _ => "MISS",
        };

        private void ShowFeedback(PracticeGroundTap.Judgment judgment, double now)
        {
            _feedback = Feedback(judgment);
            _lastFeedback = now;
        }

        public int CancelPointer()
        {
            if (_pointerControl != 0)
                _cancelledControl = _pointerControl;
            _pointerControl = 0;
            _run.Session.CancelSeekDrag(_seekDrag);
            _seekDrag = null;
            return _cancelledControl;
        }

        public void Dispose()
        {
            try
            {
                _run.Dispose();
            }
            finally
            {
                try
                {
                    _skyPalette.Dispose();
                }
                finally
                {
                    _lease.Dispose();
                    _attempt = null;
                }
            }
        }
    }
}
