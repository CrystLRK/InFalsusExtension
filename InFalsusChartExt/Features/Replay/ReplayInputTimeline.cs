using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    internal enum ReplayInputPhase
    {
        KeyDown,
        KeyUp,
        Pointer,
        GameTick,
        Skynote,
        SegmentStart,
        GroundContact,
        GroundEvaluation
    }

    internal readonly record struct ReplayInputEntry<T>(
        double ChartTimeMs,
        ReplayInputPhase Phase,
        T Input) where T : unmanaged;

    internal sealed class ReplayInputTimeline<T> where T : unmanaged
    {
        private readonly ReplayInputEntry<T>[] _entries;

        private ReplayInputTimeline(ReplayInputEntry<T>[] entries)
        {
            _entries = entries;
        }

        // The index is consumption order. Several consumers may share the same
        // chart time, and a reset can start a segment at an earlier chart time.
        internal ReadOnlySpan<ReplayInputEntry<T>> Entries => _entries;

        // The file reader transfers its private array after complete validation.
        internal static ReplayInputTimeline<T> FromValidatedEntries(ReplayInputEntry<T>[] entries)
            => new ReplayInputTimeline<T>(entries);

        internal sealed class Recorder
        {
            private readonly int _maxEntries;
            private List<ReplayInputEntry<T>> _entries;

            internal Recorder(int maxEntries)
            {
                if (maxEntries <= 0)
                    throw new ArgumentOutOfRangeException(nameof(maxEntries));

                _maxEntries = maxEntries;
                _entries = new List<ReplayInputEntry<T>>(Math.Min(maxEntries, 256));
            }

            internal bool TryRecord(double chartTimeMs, ReplayInputPhase phase, T input)
            {
                if ((uint)phase > (uint)ReplayInputPhase.GroundEvaluation || phase == ReplayInputPhase.SegmentStart)
                {
                    Abort();
                    return false;
                }

                return TryAppend(new ReplayInputEntry<T>(chartTimeMs, phase, input));
            }

            internal bool TryBeginSegment(double chartTimeMs)
            {
                return TryAppend(new ReplayInputEntry<T>(chartTimeMs, ReplayInputPhase.SegmentStart, default));
            }

            // Called only after the owning player session confirms normal completion.
            internal bool TryComplete(out ReplayInputTimeline<T> timeline)
            {
                timeline = null;
                if (_entries == null)
                    return false;

                timeline = new ReplayInputTimeline<T>(_entries.ToArray());
                Abort();
                return true;
            }

            internal void Abort()
            {
                _entries = null;
            }

            private bool TryAppend(ReplayInputEntry<T> entry)
            {
                if (_entries == null)
                    return false;

                if (!double.IsFinite(entry.ChartTimeMs) || _entries.Count == _maxEntries)
                {
                    Abort();
                    return false;
                }

                if (_entries.Count == _entries.Capacity)
                {
                    // The List's default geometric growth can overrun the configured limit.
                    int capacity = (int)Math.Min(_maxEntries, 2L * _entries.Capacity);
                    _entries.Capacity = capacity;
                }

                _entries.Add(entry);
                return true;
            }
        }
    }
}
