using System;
using System.Collections.Generic;
using System.IO;

namespace InFalsusChartExt
{
    internal sealed class SkynoteDescriptor
    {
        internal long SourceId;
        internal long NativeId = -1;
        internal int TimeMs;
        internal int TimingGroup;
        internal double Center;
        internal double Width;
        internal float VisualY = float.NaN;
        internal bool NoInput;
        internal bool NoClip;
    }

    /// <summary>Chart-owned data only. Native bindings and inputs never enter the snapshot.</summary>
    internal sealed class SkynotePlan
    {
        internal const uint Flag = 0x04000000;
        internal const uint HeightFlag = 0x08000000;
        internal readonly List<SkynoteDescriptor> Notes = new();
        internal readonly HashSet<long> NativeIds = new();

        internal static bool IsCarrier(Icp1Codec.Note note)
            => note.Type == 1 && (note.Flags & Flag) != 0;

        internal static SkynotePlan Extract(IReadOnlyList<Icp1Codec.Note> notes,
            IReadOnlyDictionary<long, int> groups,
            HashSet<int> noInput, HashSet<int> noClip)
        {
            SkynotePlan plan = null;
            for (int i = 0; i < notes.Count; i++)
            {
                Icp1Codec.Note note = notes[i];
                if (!IsCarrier(note)) continue;
                bool height = (note.Flags & HeightFlag) != 0;
                if ((note.Flags != Flag && note.Flags != (Flag | HeightFlag)) || note.Side != 4 || note.StartMs != note.EndMs ||
                    note.StartMs > int.MaxValue ||
                    !note.TryGetScaledPair(0, out int cn, out int cd) || cd <= 0 ||
                    !note.TryGetScaledPair(1, out int en, out int ed) || ed <= 0 ||
                    !note.TryGetScaledPair(2, out int wn, out int wd) || wd <= 0 || wn <= 0 ||
                    !note.TryGetScaledPair(3, out int ewn, out int ewd) || ewd <= 0 ||
                    (!height && ((long)cn * ed != (long)en * cd || (long)wn * ewd != (long)ewn * wd)) ||
                    (height && (long)en * ewd != (long)ewn * ed))
                    throw new InvalidDataException("Invalid Skynote geometry or carrier flags");
                int group = 0;
                groups?.TryGetValue(i, out group);
                plan ??= new SkynotePlan();
                plan.Notes.Add(new SkynoteDescriptor
                {
                    SourceId = i, TimeMs = (int)note.StartMs, TimingGroup = group,
                    Center = cn / (double)cd, Width = wn / (double)wd,
                    VisualY = height ? en / (float)ed : float.NaN,
                    NoInput = noInput.Contains(group) || noClip.Contains(group),
                    NoClip = noClip.Contains(group),
                });
            }
            return plan;
        }

        internal void BindAndPrepareNative(IReadOnlyList<Icp1Codec.Note> notes,
            IReadOnlyList<long> oldIdByNew)
        {
            var bySource = new Dictionary<long, SkynoteDescriptor>();
            foreach (var descriptor in Notes) bySource.Add(descriptor.SourceId, descriptor);
            for (int i = 0; i < oldIdByNew.Count; i++)
            {
                if (!bySource.TryGetValue(oldIdByNew[i], out var descriptor)) continue;
                if (descriptor.NoInput) throw new InvalidDataException("Visual-only Skynote in native payload");
                descriptor.NativeId = i;
                NativeIds.Add(i);
                Icp1Codec.Note carrier = notes[i];
                carrier.Side = 1;
                carrier.Flags = 0;
                // lane 1, width 1 means exactly one native Tap judgment record.
                for (int pair = 0; pair < 4; pair++)
                {
                    carrier.Pairs[pair * 2] = 1;
                    carrier.Pairs[pair * 2 + 1] = 4;
                    carrier.Cipher[pair] = 1;
                }
            }
            foreach (var descriptor in Notes)
                if (!descriptor.NoInput && descriptor.NativeId < 0)
                    throw new InvalidDataException("Skynote carrier binding is incomplete");
            Notes.Sort((a, b) =>
            {
                int time = a.TimeMs.CompareTo(b.TimeMs);
                return time != 0 ? time : a.SourceId.CompareTo(b.SourceId);
            });
        }
    }
}
