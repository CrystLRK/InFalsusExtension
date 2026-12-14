using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace InFalsusChartExt
{

    /// <summary>
    /// Removes noinput positions (visual-only bands) from an active-note list
    /// (raw UnorderedListVal
    /// access: +0x10 = int[] array object, +0x18 = count).
    /// </summary>
    internal static class JudgeListFilter
    {
        private static int _errorLogs;

        internal static void Strip(
            Il2CppSystem.Collections.Generic.Dictionary<IfceRef0008.IfceRef0030, Il2Cppifapp.Game.Common.UnorderedListVal<int>> lists,
            SkyBlockPlan blockPlan,
            BombPlan bombPlan, OutsideGround outside)
        {
            try
            {
                bool hasBlocks = blockPlan != null &&
                    blockPlan.JudgeMembers.Count > 0;
                bool hasBombs = bombPlan != null &&
                    bombPlan.NativeMembers.Count > 0;
                if (!hasBlocks && !hasBombs && outside == null) return;
                if (lists == null || lists.Pointer == IntPtr.Zero) return;
                for (int side = 0; side < NativeLayoutCatalog.SideCount; side++)
                {
                    var key = (IfceRef0008.IfceRef0030)side;
                    if (!lists.ContainsKey(key)) continue;
                    StripList(
                        lists[key], side,
                        blockPlan, bombPlan, outside);
                }
            }
            catch (Exception e)
            {
                if (_errorLogs < 20) { _errorLogs++; ChartExtMod.Log.Error("[ChartExt] list strip failed: " + e); }
            }
        }

        private static void StripList(
            Il2Cppifapp.Game.Common.UnorderedListVal<int> list,
            int side, SkyBlockPlan blockPlan,
            BombPlan bombPlan, OutsideGround outside)
        {
            try
            {
                if (list == null || list.Pointer == IntPtr.Zero) return;
                IntPtr lp = list.Pointer;
                IntPtr arr = Marshal.ReadIntPtr(
                    lp + NativeLayoutCatalog.Runtime.ListItems);
                int count = Marshal.ReadInt32(
                    lp + NativeLayoutCatalog.Runtime.ListCount);
                if (arr == IntPtr.Zero || count <= 0) return;
                int capacity = Marshal.ReadInt32(
                    arr + NativeLayoutCatalog.ArrayLengthOffset);
                if (count > capacity) return;
                IntPtr data = arr + NativeLayoutCatalog.ArrayDataOffset;
                IntPtr basePtr =
                    NativeNoteSlotTable.SlotBase(side);
                int write = 0;
                for (int read = 0; read < count; read++)
                {
                    int position = Marshal.ReadInt32(data + 4 * read);
                    if (side == 1 && outside?.OwnsSlot(position) == true) continue;
                    if (basePtr != IntPtr.Zero)
                    {
                        IntPtr note = basePtr +
                            position *
                            NativeLayoutCatalog.NoteStride;
                        long id = Marshal.ReadInt64(
                            note + NativeLayoutCatalog.Note.Id);
                        if ((blockPlan != null &&
                             blockPlan.IsJudgeMember(id) &&
                             SkyBlockRuntimeSlots.IsBound(id)) ||
                            (bombPlan != null &&
                             bombPlan.IsBomb(id)))
                            continue;
                    }
                    if (write != read)
                        Marshal.WriteInt32(data + 4 * write, position);
                    write++;
                }
                if (write != count)
                    Marshal.WriteInt32(
                        lp + NativeLayoutCatalog.Runtime.ListCount, write);
            }
            catch (Exception e)
            {
                if (_errorLogs < 20) { _errorLogs++; ChartExtMod.Log.Error("[ChartExt] list strip failed: " + e); }
            }
        }
    }

}
