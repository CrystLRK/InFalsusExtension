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
        long NativeScore)
    {
        internal long Classified => (long)ExactEarly + ExactLate + NearEarly + NearLate + Shiny + Miss;

        // Group density can replace the live slice after the score was initialized.
        internal bool AllLiveRecordsProcessed => CompiledRecordCount > 0 &&
            ProcessedRecordCount == CompiledRecordCount && Classified == CompiledRecordCount &&
            ExactEarly >= 0 && ExactLate >= 0 && NearEarly >= 0 && NearLate >= 0 && Shiny >= 0 && Miss >= 0;
    }

    internal static class StandardScoreProjection
    {
        private const long BaseScore = 100_000_000;

        // The caller must supply one post-consumption snapshot from a supported
        // standard game and the same published compiled record generation.
        internal static bool TryProject(in StandardScoreSnapshot snapshot, out long projectedScore)
        {
            projectedScore = 0;
            int total = snapshot.CompiledRecordCount;
            int initialTotal = snapshot.ScoreRecordCount;
            if (total <= 0 || initialTotal <= 0 ||
                snapshot.ExactEarly < 0 || snapshot.ExactLate < 0 ||
                snapshot.NearEarly < 0 || snapshot.NearLate < 0 ||
                snapshot.Shiny < 0 || snapshot.Miss < 0)
                return false;

            long exact = (long)snapshot.ExactEarly + snapshot.ExactLate;
            long near = (long)snapshot.NearEarly + snapshot.NearLate;
            long processed = exact + near + snapshot.Shiny + snapshot.Miss;
            if (processed > total || processed != snapshot.ProcessedRecordCount)
                return false;

            long current = Calculate(total, initialTotal, processed, exact, near, snapshot.Shiny, snapshot.Miss);
            if (current != snapshot.NativeScore)
                return false;

            long remaining = total - processed;
            projectedScore = remaining == 0
                ? current
                : Calculate(total, initialTotal, total, exact, near, snapshot.Shiny + remaining, snapshot.Miss);
            return true;
        }

        private static long Calculate(
            int total, int initialTotal, long processed, long exact, long near, long shiny, long miss)
        {
            // _Tz keeps the initialization count for this special case after
            // a timing group rebuild changes the live judgment slice.
            if (processed == initialTotal && near == 0 && miss == 0)
                return BaseScore + shiny;

            // Match the divisions and operation order in _VD._Tz.
            double nearContribution = near * (50_000_000.0 / total);
            double exactContribution = (exact + shiny) * (100_000_000.0 / total);
            double unrounded = nearContribution + exactContribution + shiny;
            return Math.Clamp((long)Math.Ceiling(unrounded), 0L, BaseScore + total);
        }
    }
}
