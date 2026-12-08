using System;
using static InFalsusChartExt.PracticeGroundTap;

namespace InFalsusChartExt
{
    /// <summary>Private Hold body candidate and settlement rules for the ground judge.</summary>
    internal sealed class PracticeGroundHold
    {
        private const ulong BetterGrade = 0xFCF8F060C080;
        private const ulong StillImprovesBeforePoint = 0x1FDF9F1E3C181;
        private readonly PracticeAttemptChart.HoldTiming _timing;
        private readonly double _rangeEnd;
        private double _elapsed;
        private double _next;
        private Judgment _best;
        private bool _wasActive;
        private bool _releasedInside;

        internal PracticeGroundHold(PracticeAttemptChart.HoldTiming timing, double rangeEnd)
        {
            _timing = timing;
            _rangeEnd = rangeEnd;
            NextPoint();
        }

        internal bool HasPoint => _next <= _rangeEnd;
        internal int TailMs => _timing.TailMs;

        internal bool UpdateActive(double now, bool headComplete, uint held)
        {
            bool active = headComplete && held != 0 &&
                now >= _timing.HeadMs - 100.0 && now <= _timing.TailMs + 100.0;
            if (_wasActive && !active && now >= _timing.HeadMs && _timing.TailMs - now > 50.0)
                _releasedInside = true;
            _wasActive = active;
            return active;
        }

        internal bool Resolve(double now, int firstLane, int lastLane, uint held,
            double[] releasedAt, out Judgment judgment)
        {
            judgment = Judgment.Pending;
            double remaining = _next - now;
            if (!HasPoint || remaining > 150.0)
                return false;

            double closest = -1000.0;
            for (int lane = firstLane; lane <= lastLane; lane++)
            {
                double candidate = (held & (1u << lane)) != 0
                    ? remaining : remaining + (now - releasedAt[lane]);
                if (Math.Abs(candidate) < Math.Abs(closest))
                    closest = candidate;
            }
            Judgment candidateGrade = Classify(Math.Abs(closest), remaining);
            Judgment currentGrade = Classify(Math.Abs(remaining), remaining);
            if (Includes(BetterGrade, candidateGrade, _best))
                _best = candidateGrade;
            else if (_best == Judgment.Pending && currentGrade == Judgment.Miss)
                _best = Judgment.Miss;

            ulong remainingGrades = remaining >= 0 ? StillImprovesBeforePoint : BetterGrade;
            if (Includes(remainingGrades, currentGrade, _best) &&
                _best is not (Judgment.Shiny or Judgment.Miss))
                return false;

            judgment = _best;
            NextPoint();
            if (_releasedInside && HasPoint)
            {
                if (Includes(BetterGrade, judgment, Judgment.NearEarly))
                    judgment = Judgment.NearEarly;
                _releasedInside = false;
            }
            _best = Judgment.Pending;
            return true;
        }

        private void NextPoint()
        {
            _next = _timing.TryNextBodyPoint(ref _elapsed, out double next)
                ? next : double.PositiveInfinity;
        }

        private static bool Includes(ulong table, Judgment row, Judgment column) =>
            (table & (1UL << (7 * (int)row + (int)column))) != 0;

        private static Judgment Classify(double error, double remaining)
        {
            if (error <= 25.0)
                return Judgment.Shiny;
            if (error <= 50.0)
                return remaining > 0 ? Judgment.ExactEarly : Judgment.ExactLate;
            if (error <= 100.0)
                return remaining > 0 ? Judgment.NearEarly : Judgment.NearLate;
            return remaining < -100.0 ? Judgment.Miss : Judgment.Pending;
        }
    }
}
