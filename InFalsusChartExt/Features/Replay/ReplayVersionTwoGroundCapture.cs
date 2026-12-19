using System;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    internal sealed class ReplayVersionTwoGroundCapture
    {
        private readonly ReplayDiagnostics _diag;
        private bool Refuse(string reason)
        {
            _diag?.Fail(reason);
            return false;
        }
        private readonly ReplayTarget _target;
        private readonly byte[] _parameters;
        private readonly int _capacity;
        private readonly double _sensitivity;
        private readonly EventBuffer _events = new();

        // Attempt-local storage. Only block references grow during play.
        // Publish a separate contiguous array to the existing V2 writer.
        private sealed class EventBuffer
        {
            private const int BlockSize = 2048;
            private readonly List<ReplayRecordedEvent[]> _blocks = new();
            internal int Count { get; private set; }
            internal int Capacity => _blocks.Count * BlockSize;

            private ref ReplayRecordedEvent At(int index) =>
                ref _blocks[index / BlockSize][index % BlockSize];

            internal ReplayRecordedEventKind LastKind => At(Count - 1).Kind;

            internal void Add(in ReplayRecordedEvent value)
            {
                if (Count == Capacity) _blocks.Add(new ReplayRecordedEvent[BlockSize]);
                At(Count) = value;
                ++Count;
            }

            // Skynote precedes the latest evaluation and up to six clock refreshes.
            // Move only this suffix, including when it straddles a block boundary.
            internal void Insert(int index, in ReplayRecordedEvent value)
            {
                if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
                Add(default);
                for (int i = Count - 1; i > index; --i)
                    At(i) = At(i - 1);
                At(index) = value;
            }

            internal ReplayRecordedEvent[] ToArray()
            {
                var result = new ReplayRecordedEvent[Count];
                for (int i = 0; i < _blocks.Count; ++i)
                {
                    int offset = i * BlockSize;
                    Array.Copy(_blocks[i], 0, result, offset, Math.Min(BlockSize, Count - offset));
                }
                return result;
            }
        }

        private ReplayGroundEventTimes _lastInput;
        private ReplayRecordedEvent _lastEvaluation;
        private int _skynoteEvaluation = -1;
        private uint _held;
        private uint _groundFlags;
        private float _raw, _limited;
        private bool _pointerObserved;
        private bool _afterPause;

        internal ReplayVersionTwoGroundCapture(ReplayTarget target, ReadOnlySpan<byte> parameters, double sensitivity, ReplayDiagnostics diagnostics = null)
        {
            _diag = diagnostics;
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
            if (_events.Count >= _capacity - 2 * ReplayConsumedInput.GroundLaneCount - 4)
                return Refuse("event-capacity");
            if (after.RawCursor != state.RawCursor || after.SkyCursor != state.SkyCursor)
                return Refuse("cursor-changed-in-judge");

            if (_events.Count == 0)
            {
                if (state.PositiveDirectionSum != 0f || state.NegativeDirectionSum != 0f)
                    return Refuse("initial-direction");
                _raw = state.RawCursor;
                _limited = state.SkyCursor;
                _events.Add(ReplayRecordedEvent.Anchor(receipt.ChartTimeMs, receipt.EvaluationTimeSeconds,
                    _raw, _limited));
                _lastInput = state.LastInputSeconds;
            }
            else if (state.RawCursor != _raw || state.SkyCursor != _limited)
            {
                if (!resumed)
                    return Refuse("unobserved-cursor-change");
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
            _diag?.EventBuffer(_events.Count, _events.Capacity);
            return true;
        }

        internal void Resume() => _afterPause = true;

        internal bool ObserveSkynoteAction(double chartTimeMs)
        {
            if (_skynoteEvaluation < 0 || _events.Count >= _capacity - 1 || _pointerObserved ||
                chartTimeMs != _lastEvaluation.ChartTimeMs || _events.LastKind == ReplayRecordedEventKind.Complete)
                return false;

            _events.Insert(_skynoteEvaluation, new ReplayRecordedEvent(ReplayRecordedEventKind.SkynoteAction,
                chartTimeMs, _lastEvaluation.InputTimeSeconds, 0));
            _skynoteEvaluation = -1;
            _diag?.EventBuffer(_events.Count, _events.Capacity);
            return true;
        }

        internal bool ObservePointer(float displacement, double seconds, double sensitivity, float raw, float limited)
        {
            if (_events.Count == 0)
                return true;

            var evaluated = _lastEvaluation;
            float expectedRaw = _raw + (float)(displacement * _sensitivity);
            if (_events.Count >= _capacity - 1) return Refuse("pointer-capacity");
            if (_pointerObserved) return Refuse("duplicate-pointer");
            if (_events.LastKind == ReplayRecordedEventKind.Complete) return Refuse("pointer-after-end");
            if (evaluated.InputTimeSeconds != seconds) return Refuse("pointer-clock");
            if (sensitivity != _sensitivity) return Refuse("sensitivity-changed");
            if (!float.IsFinite(displacement) || !float.IsFinite(expectedRaw)) return Refuse("invalid-pointer");
            if (raw != expectedRaw) return Refuse("pointer-raw");
            if (limited != Math.Clamp(expectedRaw, 0f, 1f)) return Refuse("pointer-clamp");

            if (displacement != 0f)
                _events.Add(ReplayRecordedEvent.Move(evaluated.ChartTimeMs, seconds, displacement));
            _diag?.EventBuffer(_events.Count, _events.Capacity);
            _pointerObserved = true;
            _raw = raw;
            _limited = limited;
            return true;
        }

        internal ReplayRecordedGame Finish(ReplayResultSummary result)
        {
            if (_events.Count < 2 || _events.LastKind == ReplayRecordedEventKind.Complete || !result.IsValid())
                return null;

            var last = _lastEvaluation;
            _events.Add(new ReplayRecordedEvent(ReplayRecordedEventKind.Complete,
                last.ChartTimeMs, last.InputTimeSeconds, 0));
            return new ReplayRecordedGame(_target, _parameters, _events.ToArray(), result);
        }
    }
}
