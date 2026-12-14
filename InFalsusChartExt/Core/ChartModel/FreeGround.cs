using System;
using System.Collections.Generic;
using System.IO;

namespace InFalsusChartExt
{
    internal static class FreeGround
    {
        internal const uint Flag = 0x10000000;
        private const long Bound = 1L << 61;
        internal static bool Mirror;
        internal static bool IsFree(Icp1Codec.Note n) => n.Type is 1 or 2 && (n.Flags & Flag) != 0;
        internal static bool IsFree(VisualNoteDescriptor d) =>
            d.Kind is VisualNoteKind.Tap or VisualNoteKind.Hold or VisualNoteKind.Bomb && (d.Flags & Flag) != 0;
        internal static bool IsBound(VisualNoteDescriptor d) => IsFree(d) && (d.VisualId & Bound) != 0;

        internal static bool IsOutside(VisualNoteDescriptor d) =>
            IsBound(d) && Coverage(d.Pairs[0], d.Pairs[4], d.Pairs[1]).Width == 0;

        internal static (int First, int Width) Coverage(int center, int width, int denominator)
        {
            if (width <= 0 || denominator <= 0) throw new InvalidDataException("Invalid free ground dimensions");
            long left = 2L * (2L * center - width), right = 2L * (2L * center + width);
            int first = -1, count = 0;
            for (int i = 0; i < 6; i++)
                if (right > (i-1L)*denominator && left < (long)i*denominator)
                {
                    if (first < 0) first = i;
                    count++;
                }
            return (first, count);
        }

        internal readonly record struct Span(int First, int Last, int Type, int Start, int End)
        {
            internal int MainFirst => Math.Max(1, First);
            internal int MainLast => Math.Min(4, Last);
        }

        internal static void RequireReady()
        {
            var frame = ChartRuntimeContext.Current;
            if (frame?.VisualChart?.Notes.Exists(IsOutside) == true && OutsideGround.Current == null)
                throw new InvalidDataException("Outside ground notes failed to initialize");
            if (frame != null && !frame.CrossingsRestored && Crossings(frame.VisualChart, false) != null)
                throw new InvalidDataException("Cross-lane free ground notes failed to initialize");
        }

        // Use the original integer fractions, never rounded mesh coordinates.
        // An unbound visual may share its SourceId with a different native note.
        internal static Dictionary<long, Span> Crossings(VisualChart chart, bool mirror)
        {
            Dictionary<long, Span> result = null;
            if (chart == null) return null;
            foreach (var d in chart.Notes)
            {
                if (!IsBound(d)) continue;
                var (first, width) = Coverage(d.Pairs[0], d.Pairs[4], d.Pairs[1]);
                int last = first + width - 1;
                if (width < 2 || (first > 0 && last < 5)) continue;
                if (mirror && !ChartExtState.IgnoreMirror(d.TimingGroup)) (first, last) = (5 - last, 5 - first);
                (result ??= new()).Add(d.SourceId, new Span(first, last,
                    d.Kind == VisualNoteKind.Hold ? 2 : 1, (int)d.StartMs, (int)d.EndMs));
            }
            return result;
        }

        // The existing partition is the only owner of native note ids. Keep geometry
        // on the visual side, and give the judge exactly one regular lane span.
        internal static Dictionary<long, VisualNoteDescriptor> Prepare(
            IReadOnlyList<Icp1Codec.Note> notes, Dictionary<long,int> groups,
            HashSet<long> bombs)
        {
            Dictionary<long, VisualNoteDescriptor> result = null;
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                if (!IsFree(n)) continue;
                var a = n.Pairs;
                if (n.Flags != Flag || n.Side != 1 || a[0] != a[2] || a[4] != a[6] ||
                    a[1] != a[3] || a[1] != a[5] || a[1] != a[7] || n.EndMs < n.StartMs ||
                    n.EndMs > int.MaxValue || (n.Type == 1 && n.EndMs != n.StartMs))
                    throw new InvalidDataException("Malformed free ground note " + i);
                var (first, count) = Coverage(a[0], a[4], a[1]);
                groups.TryGetValue(i, out int group);
                var d = VisualNoteDescriptor.FromNative(n, bombs.Contains(i) ? VisualNoteKind.Bomb :
                    (VisualNoteKind)n.Type, VisualNoteLifetime.NoInput, group);
                d.StartCenter = d.EndCenter = (double)a[0] / a[1];
                d.StartWidth = d.EndWidth = (double)a[4] / a[1];
                (result ??= new()).Add(i, d);
                if (count == 0)
                {
                    // A valid histogram slot only. OutsideGround owns all its judgments.
                    first = count = 1;
                }
                n.Flags &= ~Flag;
                n.Side = count == 1 && first == 0 ? 2u : count == 1 && first == 5 ? 3u : 1u;
                // Main-lane initialization indexes a four-element histogram.
                // Keep one native note and restore the playable span after compilation.
                if (count > 1 && (first == 0 || first + count == 6))
                {
                    int last = Math.Min(4, first + count - 1);
                    first = Math.Max(1, first);
                    count = last - first + 1;
                }
                for (int j = 0; j < 4; ++j)
                {
                    int value = j < 2 ? first : count;
                    a[2*j] = value;
                    a[2*j+1] = 4;
                    n.Cipher[j] = value % 4 == 0 ? 4 : value % 2 == 0 ? 2 : 1;
                }
            }
            return result;
        }

        internal static void Bind(Dictionary<long, VisualNoteDescriptor> free, IReadOnlyList<long> oldIds,
            List<VisualNoteDescriptor> visuals, HashSet<long> independent)
        {
            if (free == null) return;
            for (int i = 0; i < visuals.Count; i++)
            {
                var old = visuals[i];
                if (!free.TryGetValue(old.SourceId, out var d)) continue;
                d.VisualId = old.VisualId;
                d.Lifetime = old.Lifetime;
                visuals[i] = d;
            }
            for (int i = 0; i < oldIds.Count; i++)
            {
                if (!free.TryGetValue(oldIds[i], out var d)) continue;
                d.VisualId = Bound | (long)(uint)i;
                d.SourceId = i;
                visuals.Add(d);
                independent.Add(i);
            }
        }
    }
}
