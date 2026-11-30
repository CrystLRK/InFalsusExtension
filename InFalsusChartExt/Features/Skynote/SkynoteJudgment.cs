using System;

namespace InFalsusChartExt
{
    /// <summary>Skynote-only inclusive 50ms final judgment; native Flicks are unchanged.</summary>
    internal static class SkynoteJudgment
    {
        internal static byte Candidate(double delta)
        {
            if (!double.IsFinite(delta) || delta < -50.0) return 0;
            return delta <= 50.0 ? (byte)6 : (byte)1;
        }

        internal static bool Step(double delta, bool action, ref byte grade, ref bool final)
        {
            if (!double.IsFinite(delta) || final) return false;
            if (grade > 6) throw new InvalidOperationException("Invalid Skynote judgment grade");
            byte candidate = Candidate(delta);
            if (candidate == 0 || (candidate == 6 && !action)) return false;
            grade = candidate;
            final = true;
            return true;
        }

        internal static bool Covers(double center, double width, double cursor)
            => double.IsFinite(cursor) && cursor >= center - width * 0.5 &&
               cursor <= center + width * 0.5;
    }
}
