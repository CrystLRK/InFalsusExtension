using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace InFalsusChartExt
{

    /// <summary>
    /// Temporarily changes only target native type4/type5 notes to the
    /// non-rendering sentinel type during the spawn pass. The judge pass
    /// restores the authored type, so native judgement remains unchanged.
    /// </summary>
    internal static class IndependentVisualTypeFlip
    {
        private static int _errors;

        internal static void Apply(bool spawnPhase)
        {
            try
            {
                List<ChartExtState.GroupSlot> slots =
                    ChartExtState.IndependentVisualSlots;
                for (int i = 0; i < slots.Count; i++)
                {
                    ChartExtState.GroupSlot slot = slots[i];
                    if (slot == null ||
                        (slot.Type != 4 && slot.Type != 5))
                        continue;
                    IntPtr basePtr =
                        NativeNoteSlotTable.SlotBase(slot.Side);
                    if (basePtr == IntPtr.Zero)
                        continue;
                    IntPtr note = basePtr +
                        slot.Position *
                        NativeLayoutCatalog.NoteStride;
                    long id = Marshal.ReadInt64(
                        note + NativeLayoutCatalog.Note.Id);
                    if (id != slot.Id)
                        continue;
                    int current = Marshal.ReadInt32(
                        note + NativeLayoutCatalog.Note.Type);
                    if (spawnPhase)
                    {
                        if (current == slot.Type)
                            Marshal.WriteInt32(
                                note + NativeLayoutCatalog.Note.Type,
                                6);
                    }
                    else if (current == 6)
                    {
                        Marshal.WriteInt32(
                            note + NativeLayoutCatalog.Note.Type,
                            slot.Type);
                    }
                }
            }
            catch (Exception e)
            {
                if (_errors++ < 10)
                    ChartExtMod.Log.Error(
                        "[ChartExt] independent visual type flip failed: " +
                        e);
            }
        }
    }

}
