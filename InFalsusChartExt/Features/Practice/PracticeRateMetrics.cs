using System;
using System.Diagnostics;
using System.Threading;

namespace InFalsusChartExt
{
    // One instance per stretched practice stream. Only the game thread logs.
    internal sealed class PracticeRateMetrics
    {
        private readonly double _rate;
        private long _since = Timestamp(), _previousFrame;
        private double _position;
        private double _minLead = double.PositiveInfinity;
        private int _minReady = int.MaxValue;
        private readonly Stage _frames;
        internal readonly Stage Seek, Read, Stretch, Pump, Arm, Judge, Track;

        internal PracticeRateMetrics(double rate, double startMs)
        {
            _rate = rate;
            _position = startMs;
            _frames = new Stage(this);
            Seek = new Stage(this);
            Read = new Stage(this);
            Stretch = new Stage(this);
            Pump = new Stage(this);
            Arm = new Stage(this);
            Judge = new Stage(this);
            Track = new Stage(this);
        }

        internal static long Timestamp() => Stopwatch.GetTimestamp();
        private static double Milliseconds(long ticks) => ticks * (1000d / Stopwatch.Frequency);

        internal sealed class Stage
        {
            private readonly PracticeRateMetrics _owner;
            private int _count;
            private long _sum, _max;
            private double _peakMs;

            internal Stage(PracticeRateMetrics owner) => _owner = owner;

            internal void Add(long start)
            {
                long elapsed = Timestamp() - start;
                lock (this)
                {
                    _count++;
                    _sum += elapsed;
                    if (elapsed > _max)
                    {
                        _max = elapsed;
                        _peakMs = Volatile.Read(ref _owner._position);
                    }
                }
            }

            internal string Take()
            {
                int count;
                long sum, peak;
                double at;
                lock (this)
                {
                    count = _count;
                    sum = _sum;
                    peak = _max;
                    at = _peakMs;
                    _count = 0;
                    _sum = _max = 0;
                    _peakMs = 0d;
                }
                return $"{count}/{Milliseconds(sum):F2}/{Milliseconds(peak):F2}@{at:F0}";
            }
        }

        internal void Buffer(double aheadMs, int ready)
        {
            _minLead = Math.Min(_minLead, aheadMs);
            _minReady = Math.Min(_minReady, ready);
        }

        internal void Frame(double position)
        {
            Volatile.Write(ref _position, position);
            long now = Timestamp();
            if (_previousFrame != 0) _frames.Add(_previousFrame);
            _previousFrame = now;
            if (now - _since >= Stopwatch.Frequency * 10L) Report("interval");
        }

        internal void Report(string reason)
        {
            _since = Timestamp();
            double lead = double.IsFinite(_minLead) ? _minLead : -1d;
            int ready = _minReady == int.MaxValue ? -1 : _minReady;
            _minLead = double.PositiveInfinity;
            _minReady = int.MaxValue;
            ChartExtMod.Log.Msg($"[PracticeRate] {reason} rate={_rate:F2} pos={_position:F0} minAheadMs={lead:F1} minReady={ready} " +
                $"count/totalMs/maxMs@chartMs gap={_frames.Take()} workerSeek={Seek.Take()} workerRead={Read.Take()} " +
                $"workerStretchInclDecode={Stretch.Take()} pumpInclArm={Pump.Take()} arm={Arm.Take()} judge={Judge.Take()} track={Track.Take()}");
        }
    }
}
