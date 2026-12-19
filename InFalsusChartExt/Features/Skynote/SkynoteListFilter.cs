using System;
using System.Runtime.InteropServices;

namespace InFalsusChartExt
{
    /// <summary>Removes only explicit Skynote carriers from native render/judge lists.</summary>
    internal static class SkynoteListFilter
    {
        internal static void Strip(Il2CppSystem.Collections.Generic.Dictionary<
            IfceRef0008.IfceRef0030, Il2Cppifapp.Game.Common.UnorderedListVal<int>> lists)
        {
            SkynotePlan plan = SkynoteRuntime.OwnedPlan;
            if (plan == null || plan.NativeIds.Count == 0 || lists == null) return;
            for (int side = 0; side < NativeLayoutCatalog.SideCount; side++)
            {
                var key = (IfceRef0008.IfceRef0030)side;
                if (!lists.ContainsKey(key)) continue;
                var list = lists[key];
                if (list == null) continue;
                IntPtr array = Marshal.ReadIntPtr(list.Pointer + NativeLayoutCatalog.Runtime.ListItems);
                int count = Marshal.ReadInt32(list.Pointer + NativeLayoutCatalog.Runtime.ListCount);
                if (array == IntPtr.Zero || count <= 0 ||
                    count > Marshal.ReadInt32(array + NativeLayoutCatalog.ArrayLengthOffset)) continue;
                IntPtr slots = SkynoteRuntime.SideView(side, out int slotCount);
                if (slots == IntPtr.Zero) continue;
                IntPtr data = array + NativeLayoutCatalog.ArrayDataOffset;
                int write = 0;
                for (int read = 0; read < count; read++)
                {
                    int position = Marshal.ReadInt32(data + read * 4);
                    if (position >= 0 && position < slotCount && plan.NativeIds.Contains(Marshal.ReadInt64(
                        slots + position * NativeLayoutCatalog.NoteStride + NativeLayoutCatalog.Note.Id))) continue;
                    if (write != read) Marshal.WriteInt32(data + write * 4, position);
                    write++;
                }
                if (write != count) Marshal.WriteInt32(list.Pointer + NativeLayoutCatalog.Runtime.ListCount, write);
            }
        }
    }
}
