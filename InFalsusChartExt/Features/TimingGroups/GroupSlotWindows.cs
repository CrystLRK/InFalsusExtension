using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    // An index of compiled ordinals only. No slot address or judgement record is cached.
    internal static class GroupSlotWindows
    {
        private static int _compile = -1, _chart = -1, _count;
        private static ChartExtState.GroupSlot _first;
        private static SkyVisualWindowIndex _taps;
        private static readonly List<ChartExtState.GroupSlot> NativeSlots = new();
        private static readonly List<int> Hits = new();
        private static readonly List<ChartExtState.GroupSlot> Result = new();
        private static readonly Dictionary<int, double> Positions = new();

        internal static void Reset()
        {
            _first = null;
            _taps = null;
            NativeSlots.Clear();
            Hits.Clear();
            Result.Clear();
            Positions.Clear();
        }

        private static void Ensure(List<ChartExtState.GroupSlot> slots)
        {
            if (_taps != null && _compile == ChartExtState.CompileGeneration &&
                _chart == ChartExtState.ChartGeneration && _count == slots.Count &&
                (_count == 0 || ReferenceEquals(_first, slots[0]))) return;
            Reset();
            var taps = new List<SkyVisualWindowIndex.Window>();
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (slot.Type == 1)
                {
                    taps.Add(new SkyVisualWindowIndex.Window(i, 0, slot.StartMs,
                        Math.Max(slot.StartMs, slot.EndMs) + 0.5));
                }
                else if (slot.Type == 2 || slot.Type == 4 || slot.Type == 5)
                {
                    NativeSlots.Add(slot);
                }
            }
            _taps = new SkyVisualWindowIndex(taps);
            _count = slots.Count;
            _first = _count == 0 ? null : slots[0];
            _chart = ChartExtState.ChartGeneration;
            _compile = ChartExtState.CompileGeneration;
        }

        // Buffers are consumed synchronously by the requesting draw phase.
        internal static List<ChartExtState.GroupSlot> Taps(double lower, double upper)
        {
            var slots = ChartExtState.GroupedSlots;
            if (!double.IsFinite(lower) || !double.IsFinite(upper) || lower > upper) return slots;
            Ensure(slots);
            Hits.Clear();
            if (_taps.ClockCount > 0)
                _taps.Query(0, lower, upper - lower + 0.001, 0.001, Hits);
            return Ordered(slots);
        }

        // The native spawn pass reads a live start, which can differ from the
        // authored time. Filter by type only and cache the clock per call.
        internal static List<ChartExtState.GroupSlot> Native()
        {
            Ensure(ChartExtState.GroupedSlots);
            Positions.Clear();
            return NativeSlots;
        }

        internal static double Position(int group, double now)
        {
            if (!Positions.TryGetValue(group, out double position))
                Positions.Add(group, position = TimingGroupRuntime.DebugWGroup(group, now));
            return position;
        }

        private static List<ChartExtState.GroupSlot> Ordered(List<ChartExtState.GroupSlot> slots)
        {
            Hits.Sort();
            Result.Clear();
            foreach (int ordinal in Hits) Result.Add(slots[ordinal]);
            return Result;
        }
    }
}
