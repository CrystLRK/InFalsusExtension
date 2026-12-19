using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace InFalsusChartExt
{

    /// <summary>
    /// 每个 spawn 相把生成列表内容（side+pos）记录到 ChartExtState.SpawnKeysNow：
    /// 自绘 bomb 只画"这帧游戏真正会渲染"的音符，避免开局窗口尚未展开时把还没上榜的
    /// 音符按陈旧 `_Ee` 画到判定线附近（用户看到的"开头冒出几个"瞬态）。
    /// </summary>
    internal static class BombSpawnWatch
    {
        private static int _errorLogs;

        internal static void Update(
            Il2CppSystem.Collections.Generic.Dictionary<IfceRef0008.IfceRef0030, Il2Cppifapp.Game.Common.UnorderedListVal<int>> lists)
        {
            ChartExtState.SpawnKeysNow.Clear();
            try
            {
                if (lists == null || lists.Pointer == IntPtr.Zero) return;
                for (int side = 0; side < NativeLayoutCatalog.SideCount; side++)
                {
                    var key = (IfceRef0008.IfceRef0030)side;
                    if (!lists.ContainsKey(key)) continue;
                    var list = lists[key];
                    if (list == null || list.Pointer == IntPtr.Zero) continue;
                    IntPtr lp = list.Pointer;
                    IntPtr arr = Marshal.ReadIntPtr(
                        lp + NativeLayoutCatalog.Runtime.ListItems);
                    int count = Marshal.ReadInt32(
                        lp + NativeLayoutCatalog.Runtime.ListCount);
                    if (arr == IntPtr.Zero || count <= 0 || count > NumericLimitPatch.SideNoteCapacity) continue;
                    IntPtr data = arr + NativeLayoutCatalog.ArrayDataOffset;
                    for (int i = 0; i < count; i++)
                    {
                        int pos = Marshal.ReadInt32(data + 4 * i);
                        ChartExtState.SpawnKeysNow.Add(((long)side << 32) | (uint)pos);
                    }
                }
            }
            catch (Exception e)
            {
                if (_errorLogs < 20) { _errorLogs++; ChartExtMod.Log.Error("[ChartExt] spawn watch failed: " + e); }
            }
        }
    }

}
