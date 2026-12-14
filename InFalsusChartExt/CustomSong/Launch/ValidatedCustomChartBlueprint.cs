using System;
using InFalsusChartExt.CustomSong.Config;
using InFalsusChartExt.CustomSong.Discovery;

namespace InFalsusChartExt
{
    internal sealed class ValidatedCustomChartBlueprint
    {
        internal readonly long LibraryGeneration;
        internal readonly string LogicalKey, ParserKey, SourceDigest, ConfigurationDigest;
        internal readonly CustomPreparedBindings Bindings;
        internal readonly bool AnomalyOnlyScreen, HasOutsideGround;
        internal readonly CustomAnomalyMedia AnomalyMedia;
        private readonly CustomChartSnapshot _snapshot;
        internal long ByteCount => _snapshot.ByteCount + Bindings.ByteCount + (AnomalyMedia?.ByteCount ?? 0);
        internal ValidatedCustomChartBlueprint(long generation, CustomChartPlan chart, string sourceDigest,
            string configurationDigest, CustomChartSnapshot snapshot, CustomPreparedBindings bindings,
            bool anomalyOnlyScreen, bool hasOutsideGround = false)
        {
            LibraryGeneration = generation; LogicalKey = chart.LogicalChartKey; ParserKey = chart.ParserKey;
            SourceDigest = sourceDigest; ConfigurationDigest = configurationDigest;
            _snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            Bindings = bindings ?? throw new ArgumentNullException(nameof(bindings));
            AnomalyOnlyScreen = anomalyOnlyScreen;
            HasOutsideGround = hasOutsideGround;
            AnomalyMedia = chart.AnomalyMedia;
        }
        internal CustomSnapshotRoot Instantiate() => _snapshot.Instantiate();
    }
}
