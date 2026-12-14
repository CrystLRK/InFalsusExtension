using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace InFalsusChartExt
{

    /// <summary>
    /// Removes only the native skin of 3D flick / judged-arc notes from the
    /// current spawn list. The corresponding judge list and records remain
    /// untouched, so judgement, scoring and feedback stay native.
    /// </summary>
    internal static class IndependentVisualSpawnFilter
    {
        private static int _errorLogs;

        internal static void Strip(
            Il2CppSystem.Collections.Generic.Dictionary<
                IfceRef0008.IfceRef0030,
                Il2Cppifapp.Game.Common.UnorderedListVal<int>> lists)
        {
            if (lists == null || lists.Pointer == IntPtr.Zero ||
                ChartExtState.IndependentNativeVisualIds.Count == 0)
                return;
            try
            {
                for (int side = 0;
                     side < NativeLayoutCatalog.SideCount;
                     side++)
                {
                    var key = (IfceRef0008.IfceRef0030)side;
                    if (!lists.ContainsKey(key))
                        continue;
                    StripList(lists[key], side);
                }
            }
            catch (Exception e)
            {
                if (_errorLogs++ < 10)
                    ChartExtMod.Log.Error(
                        "[ChartExt] independent visual spawn filter failed: " +
                        e);
            }
        }

        private static void StripList(
            Il2Cppifapp.Game.Common.UnorderedListVal<int> list,
            int side)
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
            IntPtr basePtr = NativeNoteSlotTable.SlotBase(side);
            if (basePtr == IntPtr.Zero)
                return;
            IntPtr data = arr + NativeLayoutCatalog.ArrayDataOffset;
            int write = 0;
            for (int read = 0; read < count; read++)
            {
                int position = Marshal.ReadInt32(
                    data + 4 * read);
                IntPtr note = basePtr +
                    position * NativeLayoutCatalog.NoteStride;
                long id = Marshal.ReadInt64(
                    note + NativeLayoutCatalog.Note.Id);
                if (ChartExtState.IndependentNativeVisualIds.Contains(id))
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
