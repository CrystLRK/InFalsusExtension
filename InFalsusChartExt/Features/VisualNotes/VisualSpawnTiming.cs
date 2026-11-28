using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// Shared visual-only spawn window. A positive lead is the time until a
    /// note reaches the judgement line in its visual timeline. The native
    /// 2000ms quick-window is a lower bound; low-speed tracks need a larger
    /// lead to remain visible while the chart is in pre-roll.
    /// </summary>
    internal static class VisualSpawnTiming
    {
        internal const double NativeQuickLeadMs = 2000.0;

        internal static bool IsFiniteTime(double value)
            => !double.IsNaN(value) &&
               !double.IsInfinity(value);

        internal static double MaxLeadMs(
            double baseSpeed,
            double depthFactor)
        {
            if (!IsFiniteTime(baseSpeed) ||
                !IsFiniteTime(depthFactor) ||
                Math.Abs(depthFactor) < 1e-9)
                return NativeQuickLeadMs;
            double dynamic = Math.Abs(
                baseSpeed / depthFactor) * 1000.0;
            if (!IsFiniteTime(dynamic) || dynamic < 0.0)
                return NativeQuickLeadMs;
            return Math.Max(
                NativeQuickLeadMs,
                dynamic);
        }

        internal static double MaxLeadMs(IntPtr track)
        {
            if (track == IntPtr.Zero)
                return NativeQuickLeadMs;
            double baseSpeed = BitConverter.Int64BitsToDouble(
                Marshal.ReadInt64(
                    track + NativeLayoutCatalog.Track.BaseSpeed));
            double depthFactor = BitConverter.Int64BitsToDouble(
                Marshal.ReadInt64(
                    track + NativeLayoutCatalog.Track.DepthFactor));
            return MaxLeadMs(baseSpeed, depthFactor);
        }

        private static Camera _cullCamera;
        private static int _cullCameraFrame = -1;
        private static readonly Plane[] CullPlanes = new Plane[6];
        private static int _planeFrame = -1;
        private static IntPtr _planeCamera;

        /// <summary>
        /// Camera-frustum visibility for independent extension visuals. This
        /// never changes the native spawn window or ordinary notes.
        /// </summary>
        internal static bool IsBoundsVisible(Bounds bounds)
        {
            if (bounds.size.sqrMagnitude < 1e-8f)
                return true;
            Camera camera = ResolveCullCamera();
            if (camera == null || camera.Pointer == IntPtr.Zero)
                return true;
            int frame = Time.frameCount;
            if (_planeFrame != frame ||
                _planeCamera != camera.Pointer)
            {
                GeometryUtility.CalculateFrustumPlanes(
                    camera, CullPlanes);
                _planeFrame = frame;
                _planeCamera = camera.Pointer;
            }
            return GeometryUtility.TestPlanesAABB(
                CullPlanes, bounds);
        }

        private static Camera ResolveCullCamera()
        {
            int frame = Time.frameCount;
            if (_cullCamera != null &&
                _cullCamera.Pointer != IntPtr.Zero &&
                _cullCamera.isActiveAndEnabled &&
                frame - _cullCameraFrame < 30)
                return _cullCamera;
            Camera camera = Camera.main;
            if (camera == null ||
                camera.orthographic ||
                (camera.cullingMask & (1 << 7)) == 0)
            {
                camera = null;
                Camera[] cameras = Camera.allCameras;
                if (cameras != null)
                {
                    for (int i = 0; i < cameras.Length; i++)
                    {
                        Camera candidate = cameras[i];
                        if (candidate == null ||
                            !candidate.isActiveAndEnabled ||
                            candidate.orthographic ||
                            (candidate.cullingMask & (1 << 7)) == 0)
                            continue;
                        if (camera == null ||
                            candidate.depth > camera.depth)
                            camera = candidate;
                    }
                }
            }
            _cullCamera = camera;
            _cullCameraFrame = frame;
            return camera;
        }
    }
}
