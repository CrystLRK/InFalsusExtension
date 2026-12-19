using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace InFalsusChartExt
{

    /// <summary>
    /// Removes ordinary Bomb ids from the native render list. The independent
    /// Bomb visual runtime owns those objects.
    /// </summary>
    internal static class BombRenderListFilter
    {
        private static int _errorLogs;

        internal static void Strip(
            Il2CppSystem.Collections.Generic.Dictionary<
                IfceRef0008.IfceRef0030,
                Il2Cppifapp.Game.Common.UnorderedListVal<int>> lists,
            BombPlan plan)
        {
            try
            {
                if (plan == null ||
                    plan.NativeMembers.Count == 0 ||
                    lists == null ||
                    lists.Pointer == IntPtr.Zero)
                    return;
                for (int side = 0;
                     side < NativeLayoutCatalog.SideCount;
                     side++)
                {
                    var key = (IfceRef0008.IfceRef0030)side;
                    if (!lists.ContainsKey(key))
                        continue;
                    StripList(lists[key], side, plan);
                }
            }
            catch (Exception e)
            {
                if (_errorLogs++ < 10)
                    ChartExtMod.Log.Error(
                        "[ChartExt] bomb render filter failed: " +
                        e);
            }
        }

        private static void StripList(
            Il2Cppifapp.Game.Common.UnorderedListVal<int> list,
            int side,
            BombPlan plan)
        {
            if (list == null || list.Pointer == IntPtr.Zero)
                return;
            IntPtr lp = list.Pointer;
            IntPtr arr = Marshal.ReadIntPtr(
                lp + NativeLayoutCatalog.Runtime.ListItems);
            int count = Marshal.ReadInt32(
                lp + NativeLayoutCatalog.Runtime.ListCount);
            if (arr == IntPtr.Zero || count <= 0)
                return;
            int capacity = Marshal.ReadInt32(
                arr + NativeLayoutCatalog.ArrayLengthOffset);
            if (count > capacity)
                return;
            IntPtr data =
                arr + NativeLayoutCatalog.ArrayDataOffset;
            IntPtr basePtr = NativeNoteSlotTable.SlotBase(side);
            if (basePtr == IntPtr.Zero)
                return;
            int write = 0;
            for (int read = 0; read < count; read++)
            {
                int position =
                    Marshal.ReadInt32(data + 4 * read);
                IntPtr note = basePtr +
                    position * NativeLayoutCatalog.NoteStride;
                long id = Marshal.ReadInt64(
                    note + NativeLayoutCatalog.Note.Id);
                if (plan.IsBomb(id))
                    continue;
                if (write != read)
                    Marshal.WriteInt32(
                        data + 4 * write, position);
                write++;
            }
            if (write != count)
                Marshal.WriteInt32(
                    lp + NativeLayoutCatalog.Runtime.ListCount,
                    write);
        }
    }

}
