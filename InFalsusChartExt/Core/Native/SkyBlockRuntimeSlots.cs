// Code organization: SkyBlock native slot binding. Runtime behavior is unchanged.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace InFalsusChartExt
{
    internal static class SkyBlockRuntimeSlots
    {
        private static readonly Dictionary<long, ChartExtState.SideSlot>
            SlotsById =
                new Dictionary<long, ChartExtState.SideSlot>(256);
        private static readonly HashSet<long> BoundIds =
            new HashSet<long>();
        private static readonly List<SkyBlockMember> Pending =
            new List<SkyBlockMember>();
        private const int MaxBindingAttempts = 32;
        private static readonly IntPtr[] LastBases =
            new IntPtr[NativeLayoutCatalog.SideCount];
        private static int _generation = -1;
        private static int _slotCount = -1;
        private static int _pendingCursor;
        internal static int BindingVersion { get; private set; }

        internal static bool Ensure(SkyBlockPlan plan)
        {
            if (plan == null) return false;
            if (_generation != plan.Generation)
            {
                Reset();
                _generation = plan.Generation;
                Pending.AddRange(plan.Members);
            }
            if (Pending.Count == 0) return true;
            bool sourceChanged = _slotCount != ChartExtState.SkyAreaSlots.Count;
            if (sourceChanged)
            {
                SlotsById.Clear();
                foreach (ChartExtState.SideSlot slot in ChartExtState.SkyAreaSlots)
                    if (slot != null) SlotsById[slot.Id] = slot;
                _slotCount = ChartExtState.SkyAreaSlots.Count;
            }
            for (int side = 0; side < LastBases.Length; side++)
            {
                IntPtr current = NativeNoteSlotTable.SlotBase(side);
                if (LastBases[side] != current) sourceChanged = true;
                LastBases[side] = current;
            }
            // Native arrays may be absent during the first call. Only actual
            // bindings leave the bounded pending queue; failed attempts never
            // turn into a permanently successful "all members visited" cache.
            // Initial publication and newly available arrays retain the old
            // immediate binding behavior. Only unchanged incomplete sources
            // use bounded retries; they never cause a full scan each frame.
            int attempts = sourceChanged ? Pending.Count :
                Math.Min(MaxBindingAttempts, Pending.Count);
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                if (_pendingCursor >= Pending.Count) _pendingCursor = 0;
                SkyBlockMember member = Pending[_pendingCursor];
                int side = member.Side;
                int position = member.Position;
                if (SlotsById.TryGetValue(member.Id, out ChartExtState.SideSlot slot))
                {
                    side = slot.Side;
                    position = slot.Position;
                }
                IntPtr basePtr = NativeNoteSlotTable.SlotBase(side);
                bool valid = position >= 0 && basePtr != IntPtr.Zero;
                if (valid)
                {
                    IntPtr note = basePtr + position * NativeLayoutCatalog.NoteStride;
                    valid = Marshal.ReadInt64(note + NativeLayoutCatalog.Note.Id) == member.Id &&
                        Marshal.ReadInt32(note + NativeLayoutCatalog.Note.Type) == 5;
                }
                if (!valid)
                {
                    _pendingCursor++;
                    continue;
                }
                member.Side = side;
                member.Position = position;
                BoundIds.Add(member.Id);
                BindingVersion++;
                int last = Pending.Count - 1;
                Pending[_pendingCursor] = Pending[last];
                Pending.RemoveAt(last);
            }
            return true;
        }

        internal static bool IsBound(long id)
            => BoundIds.Contains(id);

        internal static bool TryNote(
            SkyBlockMember member, out IntPtr note)
        {
            note = IntPtr.Zero;
            if (member == null ||
                member.Side < 0 || member.Position < 0)
                return false;
            IntPtr basePtr =
                NativeNoteSlotTable.SlotBase(member.Side);
            if (basePtr == IntPtr.Zero) return false;
            IntPtr candidate = basePtr +
                member.Position *
                NativeLayoutCatalog.NoteStride;
            if (Marshal.ReadInt64(
                    candidate + NativeLayoutCatalog.Note.Id) !=
                    member.Id ||
                Marshal.ReadInt32(
                    candidate + NativeLayoutCatalog.Note.Type) != 5)
                return false;
            note = candidate;
            return true;
        }

        internal static void Reset()
        {
            SlotsById.Clear();
            BoundIds.Clear();
            _generation = -1;
            Pending.Clear();
            _pendingCursor = 0;
            _slotCount = -1;
            Array.Clear(LastBases, 0, LastBases.Length);
            BindingVersion++;
        }
    }
}
