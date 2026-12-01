using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Role-based target catalog for the verified master scene, built only on owner changes.</summary>
    internal static class TrackFadeTargetPolicy
    {
        internal static bool IsTargetPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string[] parts = path.Split('/');
            foreach (string part in parts)
                if (part.IndexOf("Keybind3DContainer", StringComparison.Ordinal) >= 0 ||
                    part.StartsWith("IFCE_", StringComparison.Ordinal)) return false;
            if (path == "JUDGEMENT_LINE/JUDGE_SKY/SKY") return true;
            return parts[0] is "MAIN_TRACK" or "SHIFT" or "SPACE" or "FRAME" or
                "COLORED_RAILS" or "TRACK_LEFT_END" or "TRACK_RIGHT_END" or "TRACK_FLOOR_END";
        }

        internal static bool Collect(Il2Cppifapp.Game.Scenes.Game.Track track,
            List<MeshRenderer> output, HashSet<long> pointers)
        {
            IntPtr ptr = Marshal.ReadIntPtr(track.Pointer + NativeLayoutCatalog.Track.MasterScene);
            if (ptr == IntPtr.Zero) return false;
            var master = new Transform(ptr);
            if (master == null) return false;
            Transform notes = track.notesContainer;
            var renderers = master.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers == null) return false;
            foreach (MeshRenderer renderer in renderers)
            {
                if (renderer == null) continue;
                Transform current = renderer.transform;
                if (notes != null && current.IsChildOf(notes)) continue;
                var parts = new List<string>();
                bool protectedUi = false;
                int depth = 0;
                while (current != null && current.Pointer != master.Pointer && depth++ < 64)
                {
                    if (current.GetComponent<Il2CppFastText.FastText>() != null ||
                        current.GetComponent<Il2Cppifapp.Game.UI.Common.Constrained2D>() != null)
                        protectedUi = true;
                    parts.Add(current.name);
                    current = current.parent;
                }
                if (protectedUi || current == null || current.Pointer != master.Pointer) continue;
                parts.Reverse();
                if (!IsTargetPath(string.Join("/", parts))) continue;
                if (pointers.Add(renderer.Pointer.ToInt64())) output.Add(renderer);
            }
            return output.Count > 0;
        }
    }
}
