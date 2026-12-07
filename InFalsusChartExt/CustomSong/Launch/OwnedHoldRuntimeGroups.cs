using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>Isolates ordinary custom Hold heads in the final owned native payload.</summary>
    internal static class OwnedHoldRuntimeGroups
    {
        internal static int Apply(IReadOnlyList<Icp1Codec.Note> notes)
        {
            if (notes == null || notes.Count == 0) return 0;
            int targets = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                CustomCompileBudget.Check();
                if (IsHead(notes[i])) targets++;
            }
            if (targets == 0) return 0;

            // Reserve every other object's final group, including explicit no-head Holds.
            // Call only after Sky aliases: no later alias may collide with a recovered head.
            var used = new HashSet<long>();
            for (int i = 0; i < notes.Count; i++)
            {
                CustomCompileBudget.Check();
                var note = notes[i];
                if (note != null && !IsHead(note)) used.Add(note.Group);
            }
            long next = 0;
            int changed = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                CustomCompileBudget.Check();
                var note = notes[i];
                if (!IsHead(note)) continue;
                if (note.Group >= 0 && used.Add(note.Group)) continue;
                while (!used.Add(next)) next++;
                note.Group = next++;
                changed++;
            }
            return changed;
        }

        private static bool IsHead(Icp1Codec.Note note)
            => note != null && note.Type == 2 && (note.Flags & 0x100) == 0;
    }
}
