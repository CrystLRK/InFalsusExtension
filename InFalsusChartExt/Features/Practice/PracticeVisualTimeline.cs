using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    /// <summary>Signed scroll coordinates for an independent attempt's chart.</summary>
    internal sealed class PracticeVisualTimeline
    {
        private readonly double _initialMainSpeed;
        private readonly TimingGroupRuntime.SpeedCurve _main = new();
        private readonly Dictionary<int, TimingGroupRuntime.SpeedCurve> _groups = new();

        internal PracticeVisualTimeline(CustomSnapshotRoot chart)
        {
            _initialMainSpeed = IndependentVisualClock.ReadInitialGlobalSpeed(chart.Native.Events);
            var main = new List<(double Time, double Mult, int Order)>(chart.State.SpeedEvents.Count);
            foreach (var item in chart.State.SpeedEvents)
                main.Add((item.TimeMs, item.Mult, item.SourceOrder));
            _main.Build(main);

            var groups = new Dictionary<int, List<(double Time, double Mult, int Order)>>();
            foreach (var item in chart.State.GroupSpeeds)
            {
                if (!groups.TryGetValue(item.Group, out var events))
                {
                    events = new List<(double Time, double Mult, int Order)>();
                    groups.Add(item.Group, events);
                }
                events.Add((item.TimeMs, item.Mult, item.SourceOrder));
            }
            foreach (var (group, events) in groups)
            {
                var curve = new TimingGroupRuntime.SpeedCurve();
                curve.Build(events, extendFirst: true);
                _groups.Add(group, curve);
            }
        }

        internal double PositionMs(int timingGroup, double chartTimeMs)
        {
            if (timingGroup <= 0)
                return chartTimeMs < 0 ? chartTimeMs * _initialMainSpeed : _main.Evaluate(chartTimeMs);
            double time = Math.Max(0, chartTimeMs);
            return _groups.TryGetValue(timingGroup, out var curve) ? curve.Evaluate(time) : time;
        }

        internal double OffsetMs(int timingGroup, double noteTimeMs, double playTimeMs) =>
            PositionMs(timingGroup, noteTimeMs) - PositionMs(timingGroup, playTimeMs);
    }
}
