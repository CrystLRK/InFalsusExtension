using System;

namespace InFalsusChartExt
{
    /// <summary>Complete _VD._nz grade/update/final flow, independent of native Flicks.</summary>
    internal static class SkynoteJudgment
    {
        internal static byte Candidate(double relative)
        {
            double absolute = Math.Abs(relative);
            if (absolute <= 50.0) return 6;
            if (absolute <= 100.0) return (byte)((relative <= 0.0 ? 1 : 0) + 4);
            if (absolute <= 200.0) return (byte)((relative <= 0.0 ? 1 : 0) + 2);
            return (byte)(relative < -200.0 ? 1 : 0);
        }

        internal static bool Step(double relative, bool action, ref byte grade, ref bool final)
        {
            if (!double.IsFinite(relative) || relative > 200.0 || final) return false;
            if (grade > 6) throw new InvalidOperationException("Invalid Skynote judgment grade");
            byte candidate = Candidate(relative);
            ulong mask = relative >= 0.0 ? 0x1FDF9F1E3C181UL : 0xFCF8F060C080UL;
            bool allows = ((1UL << (7 * candidate + grade)) & mask) != 0;
            if (allows && (action || candidate == 1)) grade = candidate;
            final = true;
            if (relative < 0.0)
            {
                if (allows) final = grade == 6;
            }
            else final = false;
            return final;
        }

        internal static bool Covers(double center, double width, double cursor)
            => double.IsFinite(cursor) && cursor >= center - width * 0.5 &&
               cursor <= center + width * 0.5;
    }
}
