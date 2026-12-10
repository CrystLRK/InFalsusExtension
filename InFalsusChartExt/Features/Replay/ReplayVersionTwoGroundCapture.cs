using System;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    internal sealed class ReplayVersionTwoGroundCapture
    {
        private readonly ReplayTarget _target;
        private readonly byte[] _parameters;
        private readonly int _capacity;
        private readonly double _sensitivity;
        private readonly List<ReplayRecordedEvent> _events = new();
        private ReplayGroundEventTimes _lastInput;
        private ReplayRecordedEvent _lastEvaluation;
        private int _skynoteEvaluation = -1;
        private uint _held;
        private uint _groundFlags;
        private float _raw, _limited;
        private bool _pointerObserved;
        private bool _afterPause;

        internal ReplayVersionTwoGroundCapture(ReplayTarget target, ReadOnlySpan<byte> parameters, double sensitivity)
        {
            _target = target;
            _sensitivity = sensitivity;
            _parameters = new byte[parameters.Length + sizeof(double)];
            parameters.CopyTo(_parameters);
            BinaryPrimitives.WriteDoubleLittleEndian(_parameters.AsSpan(parameters.Length), sensitivity);
            _capacity = ReplayFile.VersionTwoRecordingCapacity(target, _parameters.Length);
        }

        internal bool Observe(in ReplayNativeInputReceipt receipt)
        {
            bool resumed = _afterPause;
            _afterPause = false;
            var state = receipt.Before;
            var after = receipt.After;
            if (_events.Count >= _capacity - 2 * ReplayConsumedInput.GroundLaneCount - 4 ||
                after.RawCursor != state.RawCursor || after.SkyCursor != state.SkyCursor)
                return false;

            if (_events.Count == 0)
            {
                if (state.PositiveDirectionSum != 0f || state.NegativeDirectionSum != 0f)
                    return false;
                _raw = state.RawCursor;
                _limited = state.SkyCursor;
                _events.Add(ReplayRecordedEvent.Anchor(receipt.ChartTimeMs, receipt.EvaluationTimeSeconds,
                    _raw, _limited));
                _lastInput = state.LastInputSeconds;
            }
            else if (state.RawCursor != _raw || state.SkyCursor != _limited)
            {
                if (!resumed)
                    return false;
                _raw = state.RawCursor;
                _limited = state.SkyCursor;
                _events.Add(ReplayRecordedEvent.Anchor(receipt.ChartTimeMs, receipt.EvaluationTimeSeconds,
                    _raw, _limited));
            }

            for (int lane = 0; lane < ReplayConsumedInput.GroundLaneCount; lane++)
            {
                uint bit = 1u << lane;
                bool down = (state.Held & bit) != 0;
                double time = state.LastInputSeconds.At(lane);
                if (((_held ^ state.Held) & bit) != 0 || time != _lastInput.At(lane))
                {
                    _events.Add(new ReplayRecordedEvent(
                        down ? ReplayRecordedEventKind.GroundDown : ReplayRecordedEventKind.GroundUp,
                        receipt.ChartTimeMs, time, (ulong)lane));
                }
            }
            uint flags = state.Pressed | (state.Consumed << ReplayConsumedInput.GroundLaneCount);
            if (flags != _groundFlags)
            {
                _events.Add(new ReplayRecordedEvent(ReplayRecordedEventKind.GroundFlags,
                    receipt.ChartTimeMs, receipt.EvaluationTimeSeconds, flags));
                _groundFlags = flags;
            }

            _lastEvaluation = ReplayRecordedEvent.Evaluate(receipt.ChartTimeMs, receipt.EvaluationTimeSeconds,
                receipt.GroundClockSeconds);
            _skynoteEvaluation = _events.Count;
            _events.Add(_lastEvaluation);
            _pointerObserved = false;
            _held = state.Held;
            _lastInput = after.LastInputSeconds;
            if (_lastInput != state.LastInputSeconds)
                for (int lane = 0; lane < ReplayConsumedInput.GroundLaneCount; lane++)
                {
                    double refreshed = _lastInput.At(lane);
                    if (refreshed != state.LastInputSeconds.At(lane))
                        _events.Add(new ReplayRecordedEvent(ReplayRecordedEventKind.GroundClockRefresh,
                            receipt.ChartTimeMs, refreshed, (ulong)lane));
                }
            return true;
        }

        internal void Resume() => _afterPause = true;

        internal bool ObserveSkynoteAction(double chartTimeMs)
        {
            if (_skynoteEvaluation < 0 || _events.Count >= _capacity - 1 || _pointerObserved ||
                chartTimeMs != _lastEvaluation.ChartTimeMs || _events[^1].Kind == ReplayRecordedEventKind.Complete)
                return false;

            _events.Insert(_skynoteEvaluation, new ReplayRecordedEvent(ReplayRecordedEventKind.SkynoteAction,
                chartTimeMs, _lastEvaluation.InputTimeSeconds, 0));
            _skynoteEvaluation = -1;
            return true;
        }

        internal bool ObservePointer(float displacement, double seconds, double sensitivity, float raw, float limited)
        {
            if (_events.Count == 0)
                return true;

            var evaluated = _lastEvaluation;
            float expectedRaw = _raw + (float)(displacement * _sensitivity);
            if (_events.Count >= _capacity - 1 || _pointerObserved || _events[^1].Kind == ReplayRecordedEventKind.Complete ||
                evaluated.InputTimeSeconds != seconds || sensitivity != _sensitivity || !float.IsFinite(displacement) ||
                !float.IsFinite(expectedRaw) || raw != expectedRaw || limited != Math.Clamp(expectedRaw, 0f, 1f))
                return false;

            if (displacement != 0f)
                _events.Add(ReplayRecordedEvent.Move(evaluated.ChartTimeMs, seconds, displacement));
            _pointerObserved = true;
            _raw = raw;
            _limited = limited;
            return true;
        }

        internal ReplayRecordedGame Finish(ReplayResultSummary result)
        {
            if (_events.Count < 2 || _events[^1].Kind == ReplayRecordedEventKind.Complete || !result.IsValid())
                return null;

            var last = _lastEvaluation;
            _events.Add(new ReplayRecordedEvent(ReplayRecordedEventKind.Complete,
                last.ChartTimeMs, last.InputTimeSeconds, 0));
            return new ReplayRecordedGame(_target, _parameters, _events.ToArray(), result);
        }
    }
}
