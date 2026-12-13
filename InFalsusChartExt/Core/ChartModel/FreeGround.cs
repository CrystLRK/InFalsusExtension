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

        // The existing partition is the only owner of native note ids. Keep geometry
        // on the visual side, and give the judge exactly one regular lane span.
        internal static Dictionary<long, VisualNoteDescriptor> Prepare(
            IReadOnlyList<Icp1Codec.Note> notes, Dictionary<long,int> groups,
            HashSet<long> bombs, HashSet<long> visualOnly)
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
                    visualOnly.Add(i);
                    // Inert descriptor for BombPlan. Never encoded or scored.
                    first = count = 1;
                }
                n.Flags &= ~Flag;
                n.Side = count == 1 && first == 0 ? 2u : count == 1 && first == 5 ? 3u : 1u;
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
