using System;
using System.Buffers.Binary;

namespace InFalsusChartExt
{
    /// <summary>A private chart for one practice restart, with source Hold admission shared by gameplay and drawing.</summary>
    internal sealed class PracticeAttemptChart
    {
        // Layout of OwnedNativeValueCodec.NativeValues.Notes, after startup validation.
        private const int NoteStride = 128;
        private const int NoteTypeOffset = 20;
        private const int NoteStartOffset = 24;

        private readonly CustomSnapshotRoot _chart;
        private readonly PracticeSession.Restart _restart;

        internal PracticeAttemptChart(CustomSnapshotRoot chart, PracticeSession.Restart restart)
        {
            _chart = chart ?? throw new ArgumentNullException(nameof(chart));
            _restart = restart ?? throw new ArgumentNullException(nameof(restart));
        }

        internal int NativeNoteCount => _chart.Native.NoteCount;
        internal int VisualNoteCount => _chart.Ingress.VisualChart.Count;
        internal int AudioOffsetMs => _chart.State.HasAudioOffset ? _chart.State.AudioOffsetMs : 0;

        internal bool TryGetNativeNote(int sourceIndex, out ReadOnlyMemory<byte> note)
        {
            note = default;
            if ((uint)sourceIndex >= (uint)NativeNoteCount)
                return false;

            ReadOnlyMemory<byte> value = _chart.Native.Notes.AsMemory(sourceIndex * NoteStride, NoteStride);
            var record = value.Span;
            if (BinaryPrimitives.ReadUInt32LittleEndian(record[NoteTypeOffset..]) == (uint)VisualNoteKind.Hold &&
                !_restart.IncludesHoldStart(BinaryPrimitives.ReadUInt32LittleEndian(record[NoteStartOffset..])))
                return false;

            note = value;
            return true;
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
    }
}
