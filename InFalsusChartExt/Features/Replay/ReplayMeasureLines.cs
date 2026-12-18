using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
#if BEPINEX
using Track = ifapp.Game.Scenes.Game.Track;
#else
using Track = Il2Cppifapp.Game.Scenes.Game.Track;
#endif

namespace InFalsusChartExt
{
    /// <summary>Reissues the three measure-line transforms for an owned preview frame.</summary>
    internal sealed unsafe class ReplayMeasureLines
    {
        private readonly int MeasureSpanRva, IntegrateRva, BeginPoolRva, TakePoolRva, EndPoolRva;
        private static readonly NativeLayoutCatalog.TrackPool FloorPool = new("MeasureFloor");
        private static readonly NativeLayoutCatalog.TrackPool SidePool = new("MeasureSide");
        private IntPtr _floor, _side;
        private const int NativeEvents = 0x50, NativeEventIndex = 0x58, NativeEventLength = 0x5C;
        private const int UsedNativeEvents = 0xE0, NativeEventStride = 32;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeSpan
        {
            internal IntPtr Data;
            internal int Count;
            private int _padding;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PoolItem
        {
            private long _flag;
            private IntPtr _object;
            internal IntPtr Transform;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string moduleName);

        private readonly Dictionary<IntPtr, Transform> _transforms = new();
        private readonly IntPtr _module;
        private double[] _positions;
        private bool _unavailable;

        internal ReplayMeasureLines()
        {
            if (!ReplayNativeGroundReceipt.SupportsCurrentProfile()) return;
            var profile = NativeAbiProfileStore.Selected;
            MeasureSpanRva = profile.Int("Replay","measure");
            IntegrateRva = profile.Int("Replay","integrate");
            BeginPoolRva = profile.Int("Replay","begin");
            TakePoolRva = profile.Int("Replay","take");
            EndPoolRva = profile.Int("Replay","end");
            if (Math.Min(Math.Min(MeasureSpanRva,IntegrateRva), Math.Min(BeginPoolRva,Math.Min(TakePoolRva,EndPoolRva))) > 0)
                _module = GetModuleHandle("GameAssembly.dll");
        }

        internal void Present(Track track, double timeMs)
        {
            if (_unavailable || _module == IntPtr.Zero) return;
            try
            {
                var player = Il2Cppifapp.Game.LogicalNotePlayer.IfceRef0028;
                IntPtr compiled = player?.IfceRef0222?.Pointer ?? IntPtr.Zero;
                if (compiled == IntPtr.Zero || !double.IsFinite(timeMs)) return;
                _positions ??= ReadPositions(player.Pointer);
                double now = ReadClock(compiled, timeMs);
                IntPtr owner = track.Pointer;
                IntPtr floor = FloorPool.Read(owner);
                IntPtr side = SidePool.Read(owner);
                if (floor == IntPtr.Zero || side == IntPtr.Zero || floor == side) return;
                if (_floor != floor || _side != side)
                {
                    _transforms.Clear();
                    _floor = floor;
                    _side = side;
                }
                double speed = ReadDouble(owner, NativeLayoutCatalog.Track.BaseSpeed);
                double factor = speed / 3.333333334 * ReadDouble(owner, NativeLayoutCatalog.Track.DepthFactor);
                if (!double.IsFinite(now) ||
                    !double.IsFinite(factor) || factor == 0.0 || speed <= 0.0)
                    return;

                Vector3 leftPosition = *(Vector3*)(owner + NativeLayoutCatalog.Track.SideLeftPosition);
                Vector3 rightPosition = *(Vector3*)(owner + NativeLayoutCatalog.Track.SideRightPosition);
                Quaternion leftRotation = *(Quaternion*)(owner + NativeLayoutCatalog.Track.SideLeftRotation);
                Quaternion rightRotation = *(Quaternion*)(owner + NativeLayoutCatalog.Track.SideRightRotation);
                double radius = speed / Math.Abs(factor);
                int first = LowerBound(now - radius);
                var begin = (delegate* unmanaged<IntPtr, IntPtr, IntPtr>)(_module + BeginPoolRva);
                var end = (delegate* unmanaged<IntPtr, IntPtr, void>)(_module + EndPoolRva);
                // Both native pool scopes have already closed at the end of Track.Update.
                // Open a second scope for these two dedicated pools and retire any unused lines.
                begin(floor, IntPtr.Zero);
                bool sideOpen = false;
                try
                {
                    begin(side, IntPtr.Zero);
                    sideOpen = true;
                    for (int i = first; i < _positions.Length && _positions[i] <= now + radius; i++)
                    {
                        double depth = (_positions[i] - now) * factor;
                        float scaleZ = (float)(Math.Abs(depth) / speed) * .075f + .005f;
                        var left = Take(floor);
                        var right = Take(floor);
                        var line = Take(side);
                        if (left == null || right == null || line == null) continue;
                        Vector3 flight = new Vector3(0f, 0f, (float)depth);
                        left.SetLocalPositionAndRotation(leftPosition + flight, leftRotation);
                        right.SetLocalPositionAndRotation(rightPosition + flight, rightRotation);
                        line.localPosition = flight;
                        SetThickness(left, scaleZ);
                        SetThickness(right, scaleZ);
                        SetThickness(line, scaleZ);
                    }
                }
                finally
                {
                    try { if (sideOpen) end(side, IntPtr.Zero); }
                    finally { end(floor, IntPtr.Zero); }
                }
            }
            catch (Exception error)
            {
                _unavailable = true;
                ChartExtMod.Log.Warning("[Playback preview] measure lines: " + error.Message);
            }
        }

        private double[] ReadPositions(IntPtr player)
        {
            NativeSpan span = default;
            var read = (delegate* unmanaged<NativeSpan*, IntPtr, IntPtr, IntPtr>)(_module + MeasureSpanRva);
            read(&span, player, IntPtr.Zero);
            if (span.Count < 0 || span.Count > 1_000_000 || span.Count > 0 && span.Data == IntPtr.Zero)
                throw new InvalidOperationException("Invalid measure-line span.");
            var positions = new ReadOnlySpan<double>((void*)span.Data, span.Count).ToArray();
            Array.Sort(positions);
            return positions;
        }

        private double ReadClock(IntPtr compiled, double timeMs)
        {
            NativeSpan span = default;
            IntPtr array = Marshal.ReadIntPtr(compiled, NativeEvents);
            int start = Marshal.ReadInt32(compiled, NativeEventIndex);
            span.Count = Marshal.ReadInt32(compiled, UsedNativeEvents);
            int length = Marshal.ReadInt32(compiled, NativeEventLength) & int.MaxValue;
            if (span.Count < 0 || span.Count > length || start < 0 ||
                span.Count > 0 && (array == IntPtr.Zero ||
                    (long)start + span.Count > Marshal.ReadInt32(array, NativeLayoutCatalog.ArrayLengthOffset)))
                throw new InvalidOperationException("Invalid compiled speed events.");
            if (span.Count > 0)
                span.Data = array + NativeLayoutCatalog.ArrayDataOffset + start * NativeEventStride;
            var integrate = (delegate* unmanaged<NativeSpan*, double, double, IntPtr, double>)(_module + IntegrateRva);
            return integrate(&span, timeMs * .001, 1d, IntPtr.Zero);
        }

        private int LowerBound(double value)
        {
            int low = 0, high = _positions.Length;
            while (low < high)
            {
                int mid = low + (high - low) / 2;
                if (_positions[mid] < value) low = mid + 1;
                else high = mid;
            }
            return low;
        }

        private Transform Take(IntPtr pool)
        {
            PoolItem item = default;
            var take = (delegate* unmanaged<PoolItem*, IntPtr, IntPtr, IntPtr>)(_module + TakePoolRva);
            take(&item, pool, IntPtr.Zero);
            if (item.Transform == IntPtr.Zero) return null;
            if (!_transforms.TryGetValue(item.Transform, out var transform))
                _transforms.Add(item.Transform, transform = new Transform(item.Transform));
            return transform;
        }

        private static void SetThickness(Transform transform, float thickness)
        {
            Vector3 scale = transform.localScale;
            scale.z = thickness;
            transform.localScale = scale;
        }

        private static double ReadDouble(IntPtr address, int offset) =>
            BitConverter.Int64BitsToDouble(Marshal.ReadInt64(address, offset));
    }
}
