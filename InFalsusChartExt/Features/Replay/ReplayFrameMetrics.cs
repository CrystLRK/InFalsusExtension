using System;
using System.Diagnostics;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace InFalsusChartExt
{
    internal enum ReplayStage
    {
        Tick, Late, Maintain, Custom, Score, Details, Hud, Gui, Canvas,
        Prepare, Track, Present, Background, Hold, Sky, Judge, Before, After, Pointer, CheckEnd,
        Count
    }

    // Temporary main-thread probe. One interval runs from Tick entry to the next Tick entry.
    internal sealed class ReplayFrameMetrics
    {
        private const int Size = (int)ReplayStage.Count;
        private struct Segment
        {
            internal long Ticks;
            internal int Calls, Depth, First;
        }

        private sealed class Sample
        {
            internal readonly Segment[] Parts = new Segment[Size];
            internal int Number, Moves, Grows, Gen0, Gen1, Gen2;
            internal long Allocated, Span, Union, UntilLate, Tail;
        }

        internal readonly struct Scope : IDisposable
        {
            private readonly ReplayFrameMetrics _owner;
            private readonly int _serial;
            private readonly ReplayStage _stage;
            private readonly long _start;

            internal Scope(ReplayFrameMetrics owner, ReplayStage stage, long start)
            {
                _owner = owner;
                _serial = owner._serial;
                _stage = stage;
                _start = start;
            }

            public void Dispose()
            {
                if (_owner != null && _owner._serial == _serial && _owner.Live)
                    _owner.Close(_stage, _start, Stopwatch.GetTimestamp());
            }
        }

        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly bool _recording;
        private bool _mixed, _open, _invalid;
        private int _serial, _depth, _sequence, _duplicate, _skipped, _broken, _transition;
        private long _start, _outer, _tickEnd, _lateStart, _lateEnd;
        private int _gc0, _gc1, _gc2;
        private long _bytes;
        private long _gapTotal, _gapPeak, _tailTotal, _tailPeak, _otherTotal, _otherPeak;
        private Sample _sample = new();
        private readonly Sample[] _worst = new Sample[16];
        private readonly int[] _histogram = new int[501];
        private readonly long[] _peak = new long[Size];
        private readonly long[] _total = new long[Size];
        private readonly long[] _calls = new long[Size];
        private int _count, _min, _slow12, _slow30, _slow50, _grows, _moves;
        private long _allocated, _union, _span, _collections0, _collections1, _collections2;
        internal int Frames { get; private set; }

        private bool Live => _open && _thread == Environment.CurrentManagedThreadId;

        internal ReplayFrameMetrics(bool recording)
        {
            _recording = recording;
            for (int i = 0; i < _worst.Length; ++i) _worst[i] = new Sample();
        }

        internal static Scope Measure(ReplayStage stage)
        {
            var owner = ReplayDiagnostics.Active?.Metrics;
            return owner != null && owner.Live ? owner.Enter(stage, Stopwatch.GetTimestamp()) : default;
        }

        private Scope Enter(ReplayStage stage, long now)
        {
            if (_depth++ == 0) _outer = now;
            ref var part = ref _sample.Parts[(int)stage];
            ++part.Depth;
            ++_sequence;
            if (++part.Calls == 1) part.First = _sequence;
            if (stage == ReplayStage.Late)
            {
                if (_tickEnd == 0 || _lateStart != 0) _invalid = true;
                _lateStart = now;
            }
            return new Scope(this, stage, now);
        }

        private void Close(ReplayStage stage, long start, long now)
        {
            ref var part = ref _sample.Parts[(int)stage];
            if (--part.Depth == 0) part.Ticks += now - start;
            if (--_depth == 0) _sample.Union += now - _outer;
            if (stage == ReplayStage.Tick) _tickEnd = now;
            if (stage == ReplayStage.Late) _lateEnd = now;
        }

        internal void Move() { if (Live) ++_sample.Moves; }
        internal void Grow() { if (Live) ++_sample.Grows; }
        internal void Preference(bool value) => _mixed |= value != _recording;

        internal void Suspend()
        {
            if (_open) ++_transition;
            _open = false;
            BreakWindow();
        }

        private void BreakWindow()
        {
            _sinceGc = 0;
            _haveGc = false;
        }

        internal Scope Next(int number, long now)
        {
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            int gc0 = GC.CollectionCount(0), gc1 = GC.CollectionCount(1), gc2 = GC.CollectionCount(2);
            if (_open)
            {
                if (_sample.Number == number)
                {
                    ++_duplicate;
                    _invalid = true;
                    return default;
                }
                if (number != unchecked(_sample.Number + 1)) { ++_skipped; BreakWindow(); }
                else if (_invalid || _depth != 0 || _lateEnd == 0 || _tickEnd == 0 ||
                    _lateStart < _tickEnd || now < _lateEnd || now <= _start) { ++_broken; BreakWindow(); }
                else
                {
                    _sample.Span = now - _start;
                    _sample.UntilLate = _lateStart - _tickEnd;
                    _sample.Tail = now - _lateEnd;
                    _sample.Allocated = bytes - _bytes;
                    _sample.Gen0 = gc0 - _gc0;
                    _sample.Gen1 = gc1 - _gc1;
                    _sample.Gen2 = gc2 - _gc2;
                    Commit();
                }
            }
            ++_serial;
            _open = true;
            _invalid = false;
            _depth = _sequence = 0;
            _tickEnd = _lateStart = _lateEnd = 0;
            _bytes = bytes;
            _gc0 = gc0; _gc1 = gc1; _gc2 = gc2;
            _start = now;
            _sample.Number = number;
            _sample.Grows = _sample.Moves = 0;
            _sample.Union = 0;
            Array.Clear(_sample.Parts, 0, Size);
            return Enter(ReplayStage.Tick, now);
        }

        private static double Ms(long ticks) => ticks * 1000d / Stopwatch.Frequency;

        private static long OtherVisuals(Sample f) => Math.Max(0,
            f.Parts[(int)ReplayStage.Present].Ticks - f.Parts[(int)ReplayStage.Sky].Ticks -
            f.Parts[(int)ReplayStage.Background].Ticks - f.Parts[(int)ReplayStage.Hold].Ticks);

        private void Commit()
        {
            ++Frames;
            var f = _sample;
            double ms = Ms(f.Span);
            ++_histogram[(int)Math.Min(500, Math.Ceiling(ms))];
            if (ms >= 12) ++_slow12;
            if (ms >= 30) ++_slow30;
            if (ms >= 50) ++_slow50;
            _moves += f.Moves;
            _grows += f.Grows;
            _allocated += f.Allocated;
            _collections0 += f.Gen0; _collections1 += f.Gen1; _collections2 += f.Gen2;
            _span += f.Span;
            _union += f.Union;
            _gapTotal += f.UntilLate;
            _gapPeak = Math.Max(_gapPeak, f.UntilLate);
            _tailTotal += f.Tail;
            _tailPeak = Math.Max(_tailPeak, f.Tail);
            long other = OtherVisuals(f);
            _otherTotal += other;
            _otherPeak = Math.Max(_otherPeak, other);
            for (int i = 0; i < Size; ++i)
            {
                _peak[i] = Math.Max(_peak[i], f.Parts[i].Ticks);
                _total[i] += f.Parts[i].Ticks;
                _calls[i] += f.Parts[i].Calls;
            }
            if (_count < _worst.Length || f.Span > _worst[_min].Span)
            {
                int index = _count < _worst.Length ? _count++ : _min;
                _sample = _worst[index];
                _worst[index] = f;
                _min = 0;
                for (int i = 1; i < _count; ++i)
                    if (_worst[i].Span < _worst[_min].Span) _min = i;
            }
            ReadNativeGc();
            ReadTimings();
        }

        private int _sinceGc, _lastGc, _gcWindows;
        private long _gcDelta;
        private bool _haveGc, _gcDisabled;

        private void ReadNativeGc()
        {
            if (_gcDisabled || (_haveGc && ++_sinceGc < 16)) return;
            try
            {
                int value = Il2CppSystem.GC.CollectionCount(0);
                if (value < 0 || (_haveGc && value < _lastGc)) { _gcDisabled = true; return; }
                if (_haveGc) { ++_gcWindows; _gcDelta += value - _lastGc; }
                _lastGc = value;
                _sinceGc = 0;
                _haveGc = true;
            }
            catch { _gcDisabled = true; }
        }

        private struct Timing
        {
            private int _count;
            private double _total, _peak;
            internal bool Add(double ms)
            {
                if (!double.IsFinite(ms) || ms <= 0) return false;
                ++_count;
                _total += ms;
                _peak = Math.Max(_peak, ms);
                return true;
            }
            public override string ToString() =>
                _count == 0 ? "unknown" : $"{_count}/{_total / _count:F3}/{_peak:F3}";
        }

        private Timing _main, _wait, _render, _gpu;
        private Il2CppStructArray<FrameTiming> _buffer;
        private string _timingStop;
        private int _stale;
        private ulong _stamp;
        private void ReadTimings()
        {
            if (_timingStop != null) return;
            try
            {
                if (_buffer == null)
                {
                    if (!FrameTimingManager.IsFeatureEnabled()) { _timingStop = "disabled"; return; }
                    _buffer = new Il2CppStructArray<FrameTiming>(1);
                }
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, _buffer) != 0)
                {
                    var f = _buffer[0];
                    if (f.frameStartTimestamp > _stamp)
                    {
                        _stamp = f.frameStartTimestamp;
                        bool valid = _main.Add(f.cpuMainThreadFrameTime);
                        valid |= _wait.Add(f.cpuMainThreadPresentWaitTime);
                        valid |= _render.Add(f.cpuRenderThreadFrameTime);
                        valid |= _gpu.Add(f.gpuFrameTime);
                        if (valid) { _stale = 0; return; }
                    }
                }
                if (++_stale >= 16) _timingStop = "no-fresh-data";
            }
            catch { _timingStop = "unavailable"; }
        }

        private string Percentile(int percent)
        {
            if (Frames == 0) return "unknown";
            long rank = ((long)Frames * percent + 99) / 100;
            for (int i = 0; i < 500; ++i)
                if ((rank -= _histogram[i]) <= 0) return i.ToString();
            return ">499";
        }

        internal void Print(int generation)
        {
            string prefix = $"g={generation} ";
            ReplayDiagnostics.Message(prefix + $"recording={(_mixed ? "mixed" : _recording ? "on" : "off")} " +
                $"frames={Frames} slow12ms={_slow12} slow30ms={_slow30} slow50ms={_slow50} " +
                $"p95CeilMs={Percentile(95)} p99CeilMs={Percentile(99)} duplicate={_duplicate} skipped={_skipped} " +
                $"incomplete={_broken} transition={_transition} measuredMs={Ms(_union):F2} uncoveredMs={Ms(_span - _union):F2} " +
                $"observedMoves={_moves} growths={_grows} clrBytes={_allocated} clrGc={_collections0}/{_collections1}/{_collections2} " +
                $"il2cppGc16={_gcWindows}/{_gcDelta} disabled={_gcDisabled}");
            ReplayDiagnostics.Message(prefix + $"delayedTiming={_timingStop ?? (_buffer == null ? "unsampled" : "active")} count/avg/maxMs " +
                $"main={_main} wait={_wait} render={_render} gpu={_gpu}");
            ReplayDiagnostics.Message(prefix + $"intervals=totalMs/peakMs untilLate={Ms(_gapTotal):F3}/{Ms(_gapPeak):F3} " +
                $"tail={Ms(_tailTotal):F3}/{Ms(_tailPeak):F3} presentOther={Ms(_otherTotal):F3}/{Ms(_otherPeak):F3}");
            var line = new StringBuilder(prefix).Append("stages=totalMs/peakMs/calls");
            for (int i = 0; i < Size; ++i)
                line.Append($" {(ReplayStage)i}={Ms(_total[i]):F3}/{Ms(_peak[i]):F3}/{_calls[i]}");
            ReplayDiagnostics.Message(line.ToString());
            for (int j = 0; j < _count; ++j)
            {
                var f = _worst[j];
                line.Clear().Append(prefix).Append($"frame={f.Number} dt={Ms(f.Span):F3} untilLate={Ms(f.UntilLate):F3} " +
                    $"tail={Ms(f.Tail):F3} presentOther={Ms(OtherVisuals(f)):F3} measured={Ms(f.Union):F3} uncovered={Ms(f.Span - f.Union):F3} " +
                    $"clrBytes={f.Allocated} clrGc={f.Gen0}/{f.Gen1}/{f.Gen2} observedMoves={f.Moves} growth={f.Grows} ms/calls/first");
                for (int i = 0; i < Size; ++i)
                {
                    ref var p = ref f.Parts[i];
                    if (p.Calls != 0) line.Append($" {(ReplayStage)i}={Ms(p.Ticks):F3}/{p.Calls}/{p.First}");
                }
                ReplayDiagnostics.Message(line.ToString());
            }
        }
    }
}
