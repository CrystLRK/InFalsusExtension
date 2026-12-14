using System;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>A private chart for one practice restart, with source Hold admission shared by gameplay and drawing.</summary>
    internal sealed class PracticeAttemptChart
    {
        // Layout of OwnedNativeValueCodec.NativeValues.Notes, after startup validation.
        private const int NoteStride = 128;
        private const int NoteSideOffset = 16;
        private const int NoteTypeOffset = 20;
        private const int NoteStartOffset = 24;
        private const int NoteEndOffset = 28;
        private const int NoteLaneFirstOffset = 120;
        private const int NoteLaneLastOffset = 124;
        private const int EventStride = 32;

        internal readonly record struct HoldTiming(int HeadMs, int TailMs, double IntervalMs)
        {
            // The caller handles the head first. The original sums each interval in
            // order, then adds a tail only if at least 2 ms remain.
            internal bool TryNextBodyPoint(ref double elapsed, out double timeMs)
            {
                timeMs = default;
                double duration = (double)TailMs - HeadMs;
                double next = elapsed + IntervalMs;
                if (next <= elapsed)
                    return false;
                if (next <= duration)
                    elapsed = next;
                else if (duration - elapsed >= 2.0)
                    elapsed = duration;
                else
                    return false;
                timeMs = HeadMs + elapsed;
                return true;
            }
        }
        private readonly record struct BpmStep(double TimeMs, double Bpm);

        internal readonly record struct DrawNote(long Id, int Group, VisualNoteKind Kind, int Side,
            double Head, double Tail, float HeadCenter, float TailCenter, float HeadWidth, float TailWidth,
            bool VisualOnly, bool RetainAfterLine)
        {
            internal uint Flags { get; init; }
            internal uint AuthoredGroup { get; init; }
            internal bool IsBombArea { get; init; }
            internal float Height { get; init; } = float.NaN;
            internal ChartExtState.ArcEntry Arc { get; init; }
        }

        private readonly CustomSnapshotRoot _chart;
        private readonly Dictionary<long, FreeGround.Span> _crossings;
        private readonly Dictionary<long, VisualNoteDescriptor> _outside;
        private readonly PracticeSession.Restart _restart;
        private List<BpmStep> _mainBpm;
        private Dictionary<int, List<BpmStep>> _groupBpm;
        private PracticeVisualTimeline _visualTimeline;

        internal PracticeAttemptChart(CustomSnapshotRoot chart, PracticeSession.Restart restart)
        {
            _chart = chart ?? throw new ArgumentNullException(nameof(chart));
            _restart = restart ?? throw new ArgumentNullException(nameof(restart));
            _crossings = FreeGround.Crossings(chart.Ingress?.VisualChart, false);
            if (chart.Ingress?.VisualChart is { } visual)
                foreach (var note in visual.Notes)
                    if (FreeGround.IsOutside(note))
                        (_outside ??= new()).Add(note.SourceId, note);
        }

        internal int NativeNoteCount => _chart.Native.NoteCount;
        internal int VisualNoteCount => _chart.Ingress.VisualChart.Count;
        internal IReadOnlyList<SkynoteDescriptor> Skynotes => _chart.Ingress.Skynotes?.Notes;
        internal IReadOnlyList<ChartExtState.Flick3DEntry> ElevatedFlicks => _chart.State.Flick3DEntries;
        internal IReadOnlyList<ChartExtState.ArcEntry> Arcs => _chart.State.ArcEntries;
        internal bool HasExtendedVisual(long id) => _chart.State.IndependentNativeVisualIds.Contains(id);
        internal int AudioOffsetMs => _chart.State.HasAudioOffset ? _chart.State.AudioOffsetMs : 0;
        internal PracticeVisualTimeline VisualTimeline => _visualTimeline ??= new PracticeVisualTimeline(_chart);

        internal static (double Start, double End) GetTimeBounds(CustomSnapshotRoot chart, double audioDurationMs)
        {
            double start = 0;
            double end = audioDurationMs + (chart.State.HasAudioOffset ? chart.State.AudioOffsetMs : 0);
            ReadOnlySpan<byte> notes = chart.Native.Notes;
            for (int i = 0; i < chart.Native.NoteCount; i++)
            {
                var note = notes.Slice(i * NoteStride, NoteStride);
                int head = BinaryPrimitives.ReadInt32LittleEndian(note[NoteStartOffset..]);
                int tail = BinaryPrimitives.ReadInt32LittleEndian(note[NoteEndOffset..]);
                start = Math.Min(start, head);
                // Include a head exactly at the audio boundary in the half-open selection.
                end = Math.Max(end, Math.Max((double)tail, (double)head + 1));
            }
            return (start, end);
        }

        internal bool TryGetNativeNote(int sourceIndex, out ReadOnlyMemory<byte> note)
        {
            note = default;
            if ((uint)sourceIndex >= (uint)NativeNoteCount)
                return false;

            ReadOnlyMemory<byte> value = _chart.Native.Notes.AsMemory(sourceIndex * NoteStride, NoteStride);
            var record = value.Span;
            if (BinaryPrimitives.ReadUInt32LittleEndian(record[NoteTypeOffset..]) == (uint)VisualNoteKind.Hold &&
                !_restart.IncludesHoldStart(BinaryPrimitives.ReadInt32LittleEndian(record[NoteStartOffset..])))
                return false;

            note = value;
            return true;
        }

        internal bool TryGetHoldTiming(int sourceIndex, out HoldTiming timing)
        {
            timing = default;
            if (!TryGetNativeNote(sourceIndex, out var value))
                return false;
            var note = value.Span;
            if (BinaryPrimitives.ReadUInt32LittleEndian(note[NoteTypeOffset..]) != (uint)VisualNoteKind.Hold)
                return false;
            return TryBuildBodyTiming(note, out timing);
        }

        private bool TryBuildBodyTiming(ReadOnlySpan<byte> note, out HoldTiming timing)
        {
            timing = default;
            int head = BinaryPrimitives.ReadInt32LittleEndian(note[NoteStartOffset..]);
            int tail = BinaryPrimitives.ReadInt32LittleEndian(note[NoteEndOffset..]);
            if (tail < head)
                return false;

            if (_mainBpm == null)
                BuildBpmSteps();
            int group = _chart.State.TimingGroupOf(BinaryPrimitives.ReadInt64LittleEndian(note));
            double chartBpm = _chart.Native.Bpm;
            double bpm = group == 0
                ? BpmAt(_mainBpm, head, chartBpm)
                : BpmAt(_groupBpm.GetValueOrDefault(group), head, chartBpm > 0 ? chartBpm : 120);
            if (!double.IsFinite(bpm) || bpm <= 0)
                return false;

            double effective = bpm >= 249.99 ? bpm * 0.5 : bpm;
            double interval = 60000.0 / effective * 0.5;
            if (!double.IsFinite(interval) || interval <= 0)
                return false;

            timing = new HoldTiming(head, tail, interval);
            return true;
        }

        internal bool TryGetOrdinarySky(int sourceIndex, out DrawNote note, out HoldTiming timing)
        {
            timing = default;
            if (!TryDescribeNative(sourceIndex, out note) || note.Side != 4 ||
                note.Kind is not (VisualNoteKind.SkyArea or VisualNoteKind.Flick) ||
                _chart.State.BombAreaIds.Contains(note.Id))
                return false;
            if (note.Kind == VisualNoteKind.Flick)
                return (note.Flags & (PracticeSkyShape.FlickLeft | PracticeSkyShape.FlickRight)) != 0;
            return TryGetNativeNote(sourceIndex, out var value) && TryBuildBodyTiming(value.Span, out timing);
        }

        internal bool TryGetGroundBomb(int sourceIndex, out PracticeGroundTap marker)
        {
            marker = default;
            if (!TryGetNativeNote(sourceIndex, out var value))
                return false;
            var note = value.Span;
            long id = BinaryPrimitives.ReadInt64LittleEndian(note);
            return _chart.State.BombIds.Contains(id) && TryReadGroundHead(note, out marker);
        }

        internal bool TryGetBombArea(int sourceIndex, out DrawNote note, out HoldTiming timing)
        {
            timing = default;
            return TryDescribeNative(sourceIndex, out note) && note.IsBombArea &&
                TryGetNativeNote(sourceIndex, out var value) && TryBuildBodyTiming(value.Span, out timing);
        }

        internal bool TryGetTap(int sourceIndex, out PracticeGroundTap tap)
        {
            tap = default;
            if (!TryGetNativeNote(sourceIndex, out var value))
                return false;
            var note = value.Span;
            if (BinaryPrimitives.ReadUInt32LittleEndian(note[NoteTypeOffset..]) != (uint)VisualNoteKind.Tap)
                return false;
            long id = BinaryPrimitives.ReadInt64LittleEndian(note);
            if (_chart.State.BombIds.Contains(id) || _chart.Ingress.Skynotes?.NativeIds.Contains(id) == true)
                return false;

            return TryReadGroundHead(note, out tap);
        }

        internal bool TryGetGroundHold(int sourceIndex, out PracticeGroundTap head, out HoldTiming timing)
        {
            head = default;
            timing = default;
            return TryGetHoldTiming(sourceIndex, out timing) &&
                TryGetNativeNote(sourceIndex, out var value) && TryReadGroundHead(value.Span, out head);
        }

        // Private attempts read the snapshot before native compilation. Keep
        // authored coordinates here; the consuming attempt owns mirroring.
        private (int First, int Last) GroundLanes(ReadOnlySpan<byte> note)
        {
            if (_outside?.ContainsKey(BinaryPrimitives.ReadInt64LittleEndian(note)) == true) return (1, 0);
            if (_crossings != null && _crossings.TryGetValue(BinaryPrimitives.ReadInt64LittleEndian(note), out var span))
                return (span.First, span.Last);
            return (BinaryPrimitives.ReadInt32LittleEndian(note[NoteLaneFirstOffset..]),
                    BinaryPrimitives.ReadInt32LittleEndian(note[NoteLaneLastOffset..]));
        }

        private bool TryReadGroundHead(ReadOnlySpan<byte> note, out PracticeGroundTap tap)
        {
            tap = default;
            var (first, last) = GroundLanes(note);
            int side = BinaryPrimitives.ReadInt32LittleEndian(note[NoteSideOffset..]);
            if (side is < 1 or > 3 || first < 0 ||
                (last < first && _outside?.ContainsKey(BinaryPrimitives.ReadInt64LittleEndian(note)) != true) || last >= PracticeGroundTap.LaneCount)
                return false;
            tap = new PracticeGroundTap(BinaryPrimitives.ReadInt64LittleEndian(note),
                BinaryPrimitives.ReadInt32LittleEndian(note[NoteStartOffset..]), first, last)
            {
                Side = side,
            };
            return true;
        }

        private void BuildBpmSteps()
        {
            var main = new List<BpmStep>();
            var groups = new Dictionary<int, List<BpmStep>>();
            ReadOnlySpan<byte> events = _chart.Native.Events;
            double latest = double.NegativeInfinity;
            for (int index = 0; index < _chart.Native.EventCount; index++)
            {
                var row = events.Slice(index * EventStride, EventStride);
                uint type = BinaryPrimitives.ReadUInt32LittleEndian(row[12..]);
                if (type != 1 && type != 2)
                    continue;
                // The original scan stops at the first future BPM event; a subsequent
                // event cannot be observed before every earlier entry in that scan.
                latest = Math.Max(latest, BinaryPrimitives.ReadInt32LittleEndian(row[8..]));
                main.Add(new BpmStep(latest, BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(row[16..]))));
            }

            foreach (var speed in _chart.State.GroupSpeeds)
            {
                if (!double.IsFinite(speed.Bpm) || speed.Bpm <= 0)
                    continue;
                if (!groups.TryGetValue(speed.Group, out var steps))
                {
                    steps = new List<BpmStep>();
                    groups.Add(speed.Group, steps);
                }
                steps.Add(new BpmStep(speed.TimeMs, speed.Bpm));
            }

            _groupBpm = groups;
            _mainBpm = main;
        }

        private static double BpmAt(List<BpmStep> steps, double atMs, double fallback)
        {
            if (steps == null)
                return fallback;
            int lo = 0;
            int hi = steps.Count;
            while (lo < hi)
            {
                int mid = lo + (hi - lo) / 2;
                if (steps[mid].TimeMs <= atMs)
                    lo = mid + 1;
                else
                    hi = mid;
            }
            return lo == 0 ? fallback : steps[lo - 1].Bpm;
        }

        internal bool TryGetVisualNote(int sourceIndex, out VisualNoteDescriptor note)
        {
            note = null;
            if ((uint)sourceIndex >= (uint)VisualNoteCount)
                return false;

            var value = _chart.Ingress.VisualChart.Notes[sourceIndex];
            if (value.Kind == VisualNoteKind.Hold && !_restart.IncludesHoldStart(value.StartMs))
                return false;

            note = value;
            return true;
        }

        internal bool TryDescribeNative(int sourceIndex, out DrawNote result)
        {
            result = default;
            if (!TryGetNativeNote(sourceIndex, out var value))
                return false;
            var note = value.Span;
            long id = BinaryPrimitives.ReadInt64LittleEndian(note);
            int side = BinaryPrimitives.ReadInt32LittleEndian(note[NoteSideOffset..]);
            var type = (VisualNoteKind)BinaryPrimitives.ReadUInt32LittleEndian(note[NoteTypeOffset..]);
            if (_chart.State.BombIds.Contains(id))
                type = VisualNoteKind.Bomb;
            else if (_chart.Ingress.Skynotes?.NativeIds.Contains(id) == true)
                return false; // The private view reads SkynotePlan instead of the native Tap carrier.

            int head = BinaryPrimitives.ReadInt32LittleEndian(note[NoteStartOffset..]);
            int tail = BinaryPrimitives.ReadInt32LittleEndian(note[NoteEndOffset..]);
            bool ground = side is >= 1 and <= 3 &&
                type is VisualNoteKind.Tap or VisualNoteKind.Hold or VisualNoteKind.Bomb;
            var (first, last) = GroundLanes(note);
            VisualNoteDescriptor outside = null;
            if (ground) _outside?.TryGetValue(id, out outside);
            if (ground && outside == null && (first < 0 || last < first || last >= PracticeGroundTap.LaneCount))
                return false;
            float center = outside != null ? ((float)outside.StartCenter * 4 + 1) / 6f : ground ? (first + last + 1) / 12f : ReadCoordinate(note, 0);
            float endCenter = ground ? center : ReadCoordinate(note, 1);
            float width = outside != null ? (float)outside.StartWidth * 4 / 6f : ground ? (last - first + 1) / 6f : Math.Abs(ReadCoordinate(note, 2));
            float endWidth = ground ? width : Math.Abs(ReadCoordinate(note, 3));
            result = new DrawNote(id, _chart.State.TimingGroupOf(id), type, side,
                head, Math.Max(head, tail), center, endCenter, width, endWidth, false, false)
            {
                Flags = BinaryPrimitives.ReadUInt32LittleEndian(note[116..]),
                AuthoredGroup = BinaryPrimitives.ReadUInt32LittleEndian(note[8..]),
                IsBombArea = _chart.State.BombAreaIds.Contains(id),
            };
            return true;
        }

        private static float ReadCoordinate(ReadOnlySpan<byte> note, int pair)
            => BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(note[(40 + 12 * pair)..]));
    }
}
