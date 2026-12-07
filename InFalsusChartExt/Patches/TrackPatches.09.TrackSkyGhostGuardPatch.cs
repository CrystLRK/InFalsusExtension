using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace InFalsusChartExt
{

    /// <summary>
    /// Track._BBA is the sky-ghost-cursor update called directly from the mouse
    /// input handler (GameScene._FwA -> _VD._Qz). During a scene transition the
    /// static Track instance can still be alive while its skyGhostCursor has
    /// already been destroyed. Calling Component.get_transform on that stale
    /// object crashed inside IL2CPP Class::Init (GameAssembly +0x3690F2).
    /// Skip the update only while the native Track or its cursor is invalid.
    /// </summary>
    [HarmonyPatch]
    internal static class TrackSkyGhostGuardPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() =>
            NativePatchTargetResolver.IsAvailable(
                "trackSkyGhost");

        [HarmonyTargetMethod]
        private static System.Reflection.MethodBase TargetMethod() =>
            NativePatchTargetResolver.ResolveHarmony(
                "trackSkyGhost");

        [HarmonyPrefix]
        private static bool Prefix(Il2Cppifapp.Game.Scenes.Game.Track __instance)
        {
            if (!BuildProfile.SupportsNativeRead)
                return true;
            if (__instance == null || __instance.Pointer == IntPtr.Zero)
                return false;
            try
            {
                // UnityEngine.Object.m_CachedPtr is at +0x10. A destroyed object
                // keeps its managed wrapper but clears this native pointer.
                if (Marshal.ReadIntPtr(
                        __instance.Pointer +
                        NativeLayoutCatalog.Runtime.CachedPointer) == IntPtr.Zero)
                    return false;
                IntPtr cursor = Marshal.ReadIntPtr(
                    __instance.Pointer +
                    NativeLayoutCatalog.Track.SkyGhostCursor);
                if (cursor == IntPtr.Zero)
                    return false;
                if (Marshal.ReadIntPtr(
                        cursor + NativeLayoutCatalog.Runtime.CachedPointer) ==
                    IntPtr.Zero)
                    return false;
            }
            catch
            {
                return false;
            }
            return true;
        }
    }

}
