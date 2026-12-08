using System;

namespace InFalsusChartExt
{
    internal readonly record struct StandardScoreSnapshot(
        int CompiledRecordCount,
        int ScoreRecordCount,
        int ProcessedRecordCount,
        int ExactEarly,
        int ExactLate,
        int NearEarly,
        int NearLate,
        int Shiny,
        int Miss,
        long NativeScore);

    internal static class StandardScoreProjection
    {
        private const long BaseScore = 100_000_000;

        // The caller must supply one post-consumption snapshot from a supported
        // standard game and the same published compiled record generation.
        internal static bool TryProject(in StandardScoreSnapshot snapshot, out long projectedScore)
        {
            projectedScore = 0;
            int total = snapshot.CompiledRecordCount;
            if (total <= 0 || snapshot.ScoreRecordCount != total ||
                snapshot.ExactEarly < 0 || snapshot.ExactLate < 0 ||
                snapshot.NearEarly < 0 || snapshot.NearLate < 0 ||
                snapshot.Shiny < 0 || snapshot.Miss < 0)
                return false;

            long exact = (long)snapshot.ExactEarly + snapshot.ExactLate;
            long near = (long)snapshot.NearEarly + snapshot.NearLate;
            long processed = exact + near + snapshot.Shiny + snapshot.Miss;
            if (processed > total || processed != snapshot.ProcessedRecordCount)
                return false;

            long current = Calculate(total, processed, exact, near, snapshot.Shiny, snapshot.Miss);
            if (current != snapshot.NativeScore)
                return false;

            long remaining = total - processed;
            projectedScore = remaining == 0
                ? current
                : Calculate(total, total, exact, near, snapshot.Shiny + remaining, snapshot.Miss);
            return true;
        }

        private static long Calculate(int total, long processed, long exact, long near, long shiny, long miss)
        {
            if (processed == total && near == 0 && miss == 0)
                return BaseScore + shiny;

            // Match the divisions and operation order in _VD._Tz.
            double nearContribution = near * (50_000_000.0 / total);
            double exactContribution = (exact + shiny) * (100_000_000.0 / total);
            double unrounded = nearContribution + exactContribution + shiny;
            return Math.Clamp((long)Math.Ceiling(unrounded), 0L, BaseScore + total);
        }
    }
}
