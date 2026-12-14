using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace InFalsusChartExt
{

    internal static class SpawnOrderFilter
    {
        private const int SkySide = 4;
        private static int _errorLogs;

        internal static void StripBlockVisuals(
            Il2CppSystem.Collections.Generic.Dictionary<IfceRef0008.IfceRef0030, Il2Cppifapp.Game.Common.UnorderedListVal<int>> lists)
        {
            try
            {
                if (lists == null || lists.Pointer == IntPtr.Zero)
                    return;
                var key = (IfceRef0008.IfceRef0030)SkySide;
                if (!lists.ContainsKey(key)) return;
                var list = lists[key];
                if (list == null || list.Pointer == IntPtr.Zero)
                    return;
                IntPtr lp = list.Pointer;
                IntPtr arr = Marshal.ReadIntPtr(
                    lp + NativeLayoutCatalog.Runtime.ListItems);
                int count = Marshal.ReadInt32(
                    lp + NativeLayoutCatalog.Runtime.ListCount);
                if (arr == IntPtr.Zero || count <= 0) return;
                int arrayLength = Marshal.ReadInt32(
                    arr + NativeLayoutCatalog.ArrayLengthOffset);
                if (count > arrayLength) return;
                IntPtr data =
                    arr + NativeLayoutCatalog.ArrayDataOffset;

                SkyBlockPlan blockPlan =
                    ChartRuntimeContext.IsActive
                        ? ChartRuntimeContext.Current?.SkyBlocks
                        : null;
                if (blockPlan == null) return;
                IntPtr basePtr =
                    NativeNoteSlotTable.SlotBase(SkySide);
                if (basePtr == IntPtr.Zero) return;
                int write = 0;
                for (int read = 0; read < count; read++)
                {
                    int position = Marshal.ReadInt32(
                        data + 4 * read);
                    IntPtr note = basePtr +
                        position * NativeLayoutCatalog.NoteStride;
                    long id = Marshal.ReadInt64(
                        note + NativeLayoutCatalog.Note.Id);
                    if (blockPlan.IsVisualMember(id) &&
                        SkyBlockRuntimeSlots.IsBound(id) &&
                        !SkyBlockVisualRuntime.IsVisualAbandoned(id))
                    {
                        HideNativeTarget(id);
                        continue;
                    }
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
            catch (Exception e)
            {
                if (_errorLogs < 20)
                {
                    _errorLogs++;
                    ChartExtMod.Log.Error(
                        "[ChartExt] skyblock spawn strip failed: " +
                        e);
                }
            }
        }

        internal static void HideNativeTarget(long id)
        {
            try
            {
                Il2Cppifapp.Game.Scenes.Game.Track track =
                    Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001;
                if (track == null || track.Pointer == IntPtr.Zero)
                    return;
                HideNativeTarget(track.IfceRef0346, id);
                HideNativeTarget(track.IfceRef0347, id);
            }
            catch { }
        }

        private static void HideNativeTarget(
            IfceRef0004.IfceRef0348<long,
                Il2Cppifapp.Game.Scenes.Game.SkySafeArea> pool,
            long id)
        {
            try
            {
                if (pool == null || pool.Pointer == IntPtr.Zero)
                    return;
                HideNativeTarget(pool.IfceRef0349, id);
                HideNativeTarget(pool.IfceRef0350, id);
            }
            catch { }
        }

        private static void HideNativeTarget(
            Il2CppSystem.Collections.Generic.Dictionary<
                long,
                Il2CppSystem.ValueTuple<
                    IfceRef0004.IfceRef0351,
                    UnityEngine.GameObject,
                    UnityEngine.Transform,
                    Il2Cppifapp.Game.Scenes.Game.SkySafeArea>>
                entries,
            long id)
        {
            try
            {
                if (entries == null ||
                    entries.Pointer == IntPtr.Zero ||
                    !entries.ContainsKey(id))
                    return;
                UnityEngine.GameObject gameObject =
                    entries[id].Item2;
                if (gameObject != null &&
                    gameObject.Pointer != IntPtr.Zero &&
                    gameObject.activeSelf)
                    gameObject.SetActive(false);
            }
            catch { }
        }

    }

}
