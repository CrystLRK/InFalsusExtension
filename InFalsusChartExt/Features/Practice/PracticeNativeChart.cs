using System;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>Builds the note set of one practice attempt before the native judge is created.</summary>
    internal static class PracticeNativeChart
    {
        private const int NoteStride = 128;

        internal sealed class EmptyRangeException : InvalidOperationException { }

        internal static void RetainRange(CustomSnapshotRoot attempt, PlaybackRange range)
        {
            ArgumentNullException.ThrowIfNull(attempt);
            if (!range.Fits(range.EndMs))
                throw new ArgumentOutOfRangeException(nameof(range));

            var values = attempt.Native ?? throw new ArgumentException("Practice source has no notes.", nameof(attempt));
            var omitted = new HashSet<long>();
            uint sourceLastEnd = 0;
            for (int i = 0; i < values.NoteCount; i++)
            {
                var note = values.Notes.AsSpan(i * NoteStride, NoteStride);
                int head = BinaryPrimitives.ReadInt32LittleEndian(note[24..]);
                int tail = BinaryPrimitives.ReadInt32LittleEndian(note[28..]);
                if (tail > sourceLastEnd)
                    sourceLastEnd = (uint)tail;
                if (!Includes(range, head, tail))
                    omitted.Add(BinaryPrimitives.ReadInt64LittleEndian(note));
            }

            int count = values.NoteCount - omitted.Count;
            if (count == 0)
                throw new EmptyRangeException();

            var state = attempt.State;
            var ingress = attempt.Ingress;
            if (omitted.Count != 0)
            {
                state.NoteTimingGroup.RemoveKeys(omitted);
                ingress?.Rules?.NoteTimingGroups.RemoveKeys(omitted);
                state.IndependentNativeVisualIds.ExceptWith(omitted);
                state.SkyAreaGroupById.RemoveKeys(omitted);
                state.BombIds.ExceptWith(omitted);
                state.BombAreaIds.ExceptWith(omitted);
                state.BombAreaEntries.RemoveAll(entry => omitted.Contains(entry.NoteId));
                attempt.NegativeSkyIds?.RemoveAll(omitted.Contains);

                var retained = new byte[checked(count * NoteStride)];
                var stats = ingress?.NativeChart;
                if (stats != null)
                {
                    stats.NoteIds.RemoveAll(omitted.Contains);
                    stats.NoteIdSet.ExceptWith(omitted);
                    stats.TapCount = stats.HoldCount = stats.FlickCount = stats.SkyAreaCount = 0;
                    stats.BombCount = state.BombIds.Count;
                }

                var skyNotes = ingress?.SkyBlocks != null ? new List<Icp1Codec.Note>() : null;
                int next = 0;
                int skyCount = 0;
                for (int i = 0; i < values.NoteCount; i++)
                {
                    var note = values.Notes.AsSpan(i * NoteStride, NoteStride);
                    long id = BinaryPrimitives.ReadInt64LittleEndian(note);
                    if (omitted.Contains(id))
                        continue;
                    note.CopyTo(retained.AsSpan(next, NoteStride));
                    next += NoteStride;
                    var type = (VisualNoteKind)BinaryPrimitives.ReadUInt32LittleEndian(note[20..]);
                    if (type == VisualNoteKind.SkyArea)
                    {
                        skyCount++;
                        if (skyNotes != null)
                            skyNotes.Add(ReadSkyNote(note, id, state.SkyAreaGroupById));
                    }
                    if (stats != null)
                    {
                        switch (type)
                        {
                            case VisualNoteKind.Tap: stats.TapCount++; break;
                            case VisualNoteKind.Hold: stats.HoldCount++; break;
                            case VisualNoteKind.Flick: stats.FlickCount++; break;
                            case VisualNoteKind.SkyArea: stats.SkyAreaCount++; break;
                        }
                    }
                }
                state.ExpectedSkyAreaCount = skyCount;
                attempt.Native = new OwnedNativeValueCodec.NativeValues(values.Bpm, values.Speed, retained, values.Events);
                if (skyNotes != null)
                {
                    ingress.SkyBlocks = new OwnedSkyBlockBuilder(state)
                        .TryBuild(skyNotes, ingress.Generation, sourceLastEnd)?.ToRuntimePlan();
                    ingress.SkyBlocks?.ExcludeVisualMembers(state.IndependentNativeVisualIds);
                    if (attempt.NegativeSkyIds != null)
                        ingress.SkyBlocks?.ExcludeVisualMembers(attempt.NegativeSkyIds);
                }
            }

            if (ingress?.VisualChart is { } visual)
            {
                visual.Notes.RemoveAll(note =>
                {
                    if (Includes(range, unchecked((int)note.StartMs), unchecked((int)note.EndMs)))
                        return false;
                    visual.Ids.Remove(note.VisualId);
                    return true;
                });
            }
            if (ingress?.Skynotes is { } skynotes)
            {
                skynotes.Notes.RemoveAll(note => !Includes(range, note.TimeMs, note.TimeMs));
                skynotes.NativeIds.ExceptWith(omitted);
            }
            if (ingress?.Bombs is { } bombs)
                ingress.Bombs = bombs.RetainPracticeMembers(omitted, ingress.VisualChart);
            state.ArcEntries.RemoveAll(arc => !Includes(range, arc.TimeMs, (double)arc.TimeMs + arc.DurationMs));
            state.Flick3DEntries.RemoveAll(flick => !Includes(range, flick.TimeMs, flick.TimeMs));
        }

        private static Icp1Codec.Note ReadSkyNote(ReadOnlySpan<byte> record, long id, Dictionary<long, long> groups)
        {
            var note = new Icp1Codec.Note
            {
                Index = id,
                Group = groups.TryGetValue(id, out long authored) ? authored : BinaryPrimitives.ReadInt64LittleEndian(record[8..]),
                Side = BinaryPrimitives.ReadUInt32LittleEndian(record[16..]),
                Type = (uint)VisualNoteKind.SkyArea,
                StartMs = BinaryPrimitives.ReadUInt32LittleEndian(record[24..]),
                EndMs = BinaryPrimitives.ReadUInt32LittleEndian(record[28..]),
                Flags = BinaryPrimitives.ReadUInt32LittleEndian(record[116..]),
            };
            for (int pair = 0; pair < 4; pair++)
            {
                int offset = 32 + 12 * pair;
                note.Cipher[pair] = 1;
                note.Pairs[pair * 2] = BinaryPrimitives.ReadInt32LittleEndian(record[offset..]);
                note.Pairs[pair * 2 + 1] = BinaryPrimitives.ReadInt32LittleEndian(record[(offset + 4)..]);
            }
            return note;
        }

        private static void RemoveKeys<T>(this Dictionary<long, T> targets, HashSet<long> omitted)
        {
            foreach (long id in omitted)
                targets.Remove(id);
        }

        private static bool Includes(PlaybackRange range, double head, double tail) =>
            range.Contains(head) && tail <= range.EndMs;
    }
}

