using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>
    /// Clock consumed only by extension-owned visual objects and their windows.
    /// Native warp/inverse curves and ordinary game notes remain unchanged.
    /// </summary>
    internal static class IndependentVisualClock
    {
        private static int _generation = -1;
        private static double _initialGlobalSpeed = 1.0;

        // Complete native _ab initial-speed scan (current RVA 536540).
        // Preserve final physical order; a future event cannot set pre-roll.
        internal static double ReadInitialGlobalSpeed(byte[] nativeEvents)
        {
            if (nativeEvents == null || nativeEvents.Length % 32 != 0)
                throw new ArgumentException("Invalid visual clock event payload");
            double speed = 1.0;
            for (int offset = 0; offset < nativeEvents.Length; offset += 32)
            {
                if (BitConverter.ToUInt32(nativeEvents, offset + 8) > 0.01)
                    break;
                if (BitConverter.ToUInt32(nativeEvents, offset + 12) == 0)
                    speed = BitConverter.ToDouble(nativeEvents, offset + 16);
            }
            return Validate(speed);
        }

        internal static double ReadInitialGlobalSpeed(
            IReadOnlyList<Icp1Codec.Event> events)
        {
            if (events == null) throw new ArgumentNullException(nameof(events));
            double speed = 1.0;
            for (int i = 0; i < events.Count; i++)
            {
                Icp1Codec.Event item = events[i];
                if (item.TimeMs > 0.01) break;
                if (item.Type == 0)
                    speed = BitConverter.Int64BitsToDouble((long)item.Value1);
            }
            return Validate(speed);
        }

        internal static void Configure(int generation, double initialGlobalSpeed)
        {
            double speed = Validate(initialGlobalSpeed);
            _initialGlobalSpeed = speed;
            _generation = generation;
        }

        internal static double VisualTimeMs(int group, double timeMs)
        {
            if (group != 0 || !(timeMs < 0.0))
                return TimingGroupRuntime.VisualTimeMs(group, timeMs);
            EnsureInitialSpeed();
            return timeMs * _initialGlobalSpeed;
        }

        internal static void ResetForChartSwitch()
        {
            _generation = -1;
            _initialGlobalSpeed = 1.0;
        }

        private static void EnsureInitialSpeed()
        {
            int generation = ChartExtState.ChartGeneration;
            if (_generation == generation) return;
            // Compatibility for independent hosts/legacy callers without a
            // prepared payload. Run once per chart, never once per note.
            double speed = 1.0;
            for (int i = 0; i < ChartExtState.SpeedEvents.Count; i++)
            {
                ChartExtState.SpeedEvent item = ChartExtState.SpeedEvents[i];
                if (item.TimeMs > 0.01) break;
                speed = item.Mult;
            }
            Configure(generation, speed);
        }

        private static double Validate(double speed)
        {
            if (!double.IsFinite(speed))
                throw new ArgumentException("Non-finite visual initial speed");
            return speed;
        }
    }
}
