using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using InFalsusChartExt.CustomSong.Config;
using InFalsusChartExt.CustomSong.Discovery;

namespace InFalsusChartExt
{
    internal static class ReplayVersions
    {
        // Use the identity of the compiled rule assembly on both sides. Changing
        // the build or switching loader variants may intentionally reject a file.
        internal static string LocalRulesSha256 { get; } = Convert.ToHexString(
            SHA256.HashData(typeof(ReplayVersions).Module.ModuleVersionId.ToByteArray()));

        // Advance this revision when the replay input or judgment contract changes.
        // The two loaders ship the same v2 replay rules.
        internal static string VersionTwoRulesSha256 { get; } = Convert.ToHexString(
            SHA256.HashData("IFCE replay input judgment v2 revision 1"u8));

        // Resolve the selected difficulty from the caller's frozen generation.
        // Startup fallback without a frozen audio identity cannot certify a match.
        internal static bool TryForCustom(CustomLibraryGeneration generation, CustomChartPlan chart,
            string gameAssemblySha256, string metadataSha256, string extensionRulesSha256,
            out ReplayFileIdentity identity)
        {
            identity = default;
            var inputs = generation?.Inputs;
            if (inputs == null || generation.Retired || chart?.Song == null ||
                (uint)chart.Slot >= CustomSongSchema.DifficultyCount ||
                !generation.Library.TryGet(chart.LogicalChartKey, out var blueprint) ||
                blueprint.LibraryGeneration != generation.Number ||
                !string.Equals(blueprint.ParserKey, chart.ParserKey, StringComparison.Ordinal))
                return false;

            // A plan from another generation can have the same logical key.
            // The compiled source and if file must match this snapshot's entries.
            string source = FindDigest(inputs, chart.SourcePath);
            string config = FindDigest(inputs, Path.Combine(chart.Song.Directory, IfConfigReader.IfFileName));
            string audio = FindDigest(inputs, chart.Song.AudioFor(chart.Slot));
            if (source == null || config == null || audio == null ||
                !string.Equals(source, blueprint.SourceDigest, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(config, blueprint.ConfigurationDigest, StringComparison.OrdinalIgnoreCase))
                return false;

            var bindings = blueprint.Bindings;
            string text = FindDigest(inputs, bindings.Text.Path);
            string screen = FindDigest(inputs, bindings.Screen.Path);
            if ((bindings.Text.Error == null && text == null) ||
                (bindings.Screen.Error == null && screen == null))
                return false;

            try
            {
                using var version = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                version.AppendData("IFCE custom replay chart v1"u8);
                version.AppendData(stackalloc byte[] { (byte)chart.Slot });
                AppendDigest(version, source);
                AppendDigest(version, config);
                AppendDigest(version, audio);
                AppendOptionalDigest(version, text);
                AppendOptionalDigest(version, screen);
                AppendOptionalDigest(version, FindDigest(inputs, Path.ChangeExtension(chart.SourcePath, ".scene.json")));
                AppendOptionalDigest(version, FindDigest(inputs, blueprint.AnomalyMedia?.Path));
                version.AppendData(Encoding.UTF8.GetBytes(blueprint.ParserKey));
                if (blueprint.HasOutsideGround)
                    version.AppendData("IFCE outside ground judgments v1"u8);
                string chartSha256 = Convert.ToHexString(version.GetHashAndReset());

                identity = WithJudgmentVersion(chartSha256, gameAssemblySha256, metadataSha256, extensionRulesSha256);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        internal static ReplayFileIdentity WithJudgmentVersion(string chartSha256, string gameAssemblySha256,
            string metadataSha256, string extensionRulesSha256)
        {
            using var version = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            version.AppendData("IFCE replay judgment v1"u8);
            AppendDigest(version, gameAssemblySha256);
            AppendDigest(version, metadataSha256);
            AppendDigest(version, extensionRulesSha256);
            return new ReplayFileIdentity(chartSha256, Convert.ToHexString(version.GetHashAndReset()));
        }

        private static string FindDigest(CustomLibraryInputSnapshot inputs, string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            string relative = Path.GetRelativePath(inputs.Root, path);
            foreach (var input in inputs.Inputs)
                if (string.Equals(input.Relative, relative, StringComparison.OrdinalIgnoreCase))
                    return input.Digest;
            return null;
        }

        private static void AppendDigest(IncrementalHash hash, string digest)
        {
            if (digest?.Length != 64)
                throw new FormatException("Replay version requires a SHA-256 digest.");
            hash.AppendData(Convert.FromHexString(digest));
        }

        private static void AppendOptionalDigest(IncrementalHash hash, string digest)
        {
            hash.AppendData(stackalloc byte[] { digest == null ? (byte)0 : (byte)1 });
            if (digest != null)
                AppendDigest(hash, digest);
        }
    }
}
