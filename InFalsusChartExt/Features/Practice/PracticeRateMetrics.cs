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
        internal readonly Stage Seek, Read, Stretch, Pump, Arm, Judge, Track, Clock, Advance, Feedback;
        private readonly (Stage Stage, long Start, long End)[] _slow = new (Stage, long, long)[48];
        private int _next;
        private readonly int[] _histogram = new int[501];
        private int _count, _over50, _over100;

        private void Record(Stage stage, long start, long elapsed)
        {
            if (stage == _frames)
            {
                double ms = Milliseconds(elapsed);
                _histogram[(int)Math.Min(500, Math.Ceiling(ms))]++;
                _count++;
                if (ms > 50) _over50++;
                if (ms > 100) _over100++;
            }
            if (elapsed < Stopwatch.Frequency / 60) return;
            lock (_slow)
            {
                _slow[_next++ % _slow.Length] = (stage, start, start + elapsed);
            }
        }

        private int Percentile(double fraction)
        {
            if (_count == 0) return 0;
            int target = (int)Math.Ceiling(_count * fraction);
            for (int i = 0; i < _histogram.Length; i++)
                if ((target -= _histogram[i]) <= 0) return i;
            return 500;
        }

        private string Slow()
        {
            string label(Stage s) => s == _frames ? "gap" : s == Seek ? "seek" : s == Read ? "read" :
                s == Stretch ? "stretch" : s == Track ? "track" : s == Advance ? "advance" :
                s == Feedback ? "feedback" : s == Clock ? "clock" : s == Pump ? "pump" : s == Arm ? "arm" : "judge";
            var summary = new System.Text.StringBuilder();
            summary.Append($" p95/99ms={Percentile(.95)}/{Percentile(.99)} over50/100={_over50}/{_over100}");
            Array.Clear(_histogram, 0, _histogram.Length);
            _count = _over50 = _over100 = 0;
            lock (_slow)
            {
                Array.Sort(_slow, (a,b) => (b.End - b.Start).CompareTo(a.End - a.Start));
                for (int i = 0; i < Math.Min(5, _next); i++)
                {
                    var item = _slow[i];
                    summary.Append($" {label(item.Stage)}@{Milliseconds(item.Start):F1}-{Milliseconds(item.End):F1}[");
                    foreach (var other in _slow)
                        if (other.Stage != null && other.Stage != item.Stage && other.End > item.Start && other.Start < item.End)
                            summary.Append(label(other.Stage)).Append(' ');
                    summary.Append(']');
                }
                _next = 0;
                Array.Clear(_slow, 0, _slow.Length);
            }
            return summary.ToString();
        }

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
            Clock = new Stage(this);
            Advance = new Stage(this);
            Feedback = new Stage(this);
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
                _owner.Record(this, start, elapsed);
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
                $"workerStretchInclDecode={Stretch.Take()} pumpInclArm={Pump.Take()} arm={Arm.Take()} judge={Judge.Take()} track={Track.Take()} clock={Clock.Take()} advance={Advance.Take()} feedback={Feedback.Take()}{Slow()}");
        }
    }
}
