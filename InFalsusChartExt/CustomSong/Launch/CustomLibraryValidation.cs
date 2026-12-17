using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using InFalsusChartExt.CustomSong.Config;
using InFalsusChartExt.CustomSong.Discovery;

namespace InFalsusChartExt
{
    internal sealed class CustomNativeValidationException : Exception
    { internal CustomNativeValidationException(Exception inner) : base("Native startup validation failed: " + inner.Message, inner) { } }

    /// <summary>A terminal managed result. No active state or native objects are touched here.</summary>
    internal sealed class ValidatedCustomLibrary
    {
        internal readonly long Generation;
        internal readonly CustomLibraryPlan Plan;
        internal readonly IReadOnlyList<string> Diagnostics;
        internal readonly int Checked, Rejected;
        internal readonly long AccountedBytes;
        private readonly Dictionary<string, ValidatedCustomChartBlueprint> _charts;
        internal ValidatedCustomLibrary(long generation, CustomLibraryPlan plan,
            Dictionary<string, ValidatedCustomChartBlueprint> charts, List<string> diagnostics,
            int checkedCount, int rejected, long bytes)
        {
            Generation = generation; Plan = plan; _charts = charts;
            Diagnostics = diagnostics.AsReadOnly(); Checked = checkedCount; Rejected = rejected; AccountedBytes = bytes;
        }
        internal bool TryGet(string logicalKey, out ValidatedCustomChartBlueprint chart)
            => _charts.TryGetValue(logicalKey ?? string.Empty, out chart);
        internal IEnumerable<ValidatedCustomChartBlueprint> Charts => _charts.Values;
    }

    internal static class CustomLibraryValidation
    {
        private static long _generation;
        internal static ValidatedCustomLibrary Compile(string root, CustomCompilePolicy policy, CancellationToken cancel,
            Action<OwnedNativeValueCodec.NativeValues> validateNative = null, Action<long> accountLibrary = null)
        {
            long generation = Interlocked.Increment(ref _generation);
            cancel.ThrowIfCancellationRequested();
            if(!Directory.Exists(root)) throw new DirectoryNotFoundException("Custom chart root is unavailable after migration: "+root);
            var discovery = new StartupLibraryDiscovery();
            CustomLibraryPlan discovered = discovery.Scan(root, out string report);
            var diagnostics = new List<string> { report };
            var charts = new Dictionary<string, ValidatedCustomChartBlueprint>(StringComparer.OrdinalIgnoreCase);
            var packs = new List<CustomPackPlan>();
            long accounted = 0;
            int checkedCount = discovery.RejectedDifficulties, rejected = discovery.RejectedDifficulties;
            foreach (CustomPackPlan pack in discovered.Packs)
            {
                cancel.ThrowIfCancellationRequested();
                var songs = new List<CustomSongPlan>();
                foreach (CustomSongPlan song in pack.Songs)
                {
                    var passed = new List<CustomChartPlan>();
                    foreach (CustomChartPlan chart in song.Charts)
                    {
                        cancel.ThrowIfCancellationRequested();
                        accountLibrary?.Invoke(accounted);
                        checkedCount++;
                        ValidatedCustomChartBlueprint blueprint;
                        try
                        {
                            using var budget = new CustomCompileBudget(cancel);
                            var input = ReadSource(chart.SourcePath, cancel);
                            var compiled = new CustomChartCompiler(policy).Compile(input.bytes, chart.ParserKey);
                            budget.CheckNow();
                            var graph = CustomSnapshotRoot.FromCompiled(compiled, chart.ParserKey);
                            budget.CheckNow();
                            var snapshot = CustomChartSnapshot.Freeze(graph);
                            budget.CheckNow();
                            validateNative?.Invoke(graph.Native);
                            cancel.ThrowIfCancellationRequested();
                            var bindings = CustomPreparedBindings.Capture(chart.SourcePath, chart.ParserKey);
                            budget.CheckNow();
                            string configPath = Path.Combine(song.Directory, IfConfigReader.IfFileName);
                            if (!discovery.ContentDigests.TryGetValue(configPath, out string digest))
                                throw new InvalidDataException("configuration identity was not captured");
                            blueprint = new ValidatedCustomChartBlueprint(generation, chart, input.digest, digest,
                                snapshot, bindings, compiled.AnomalyOnlyScreen,
                                graph.Ingress?.VisualChart?.Notes.Exists(FreeGround.IsOutside) == true);
                        }
                        catch (Exception error) when (error is not OperationCanceledException && error is not OutOfMemoryException && error is not CustomNativeValidationException)
                        {
                            rejected++;
                            diagnostics.Add($"difficulty rejected song='{song.Config.Id}' slot={chart.Slot} path='{chart.SourcePath}' stage=compile: {error.Message}");
                            continue;
                        }
                        // This is a whole-library failure, not a reason to discard whichever
                        // otherwise-valid difficulty happened to be scanned last.
                        long next = checked(accounted + blueprint.ByteCount + 4096L +
                            2L * (chart.SourcePath.Length + chart.LogicalChartKey.Length + chart.ParserKey.Length));
                        if (next > CustomChartSnapshot.MaximumBytes)
                            throw new InvalidDataException($"Startup library cache budget {next} exceeds {CustomChartSnapshot.MaximumBytes}");
                        accountLibrary?.Invoke(next);
                        charts.Add(chart.LogicalChartKey, blueprint);
                        accounted = next; passed.Add(chart);
                    }
                    if (passed.Count == 0) continue;
                    var accepted = new CustomSongPlan(song.Directory, song.Config, song.BaseName,
                        song.Titles, song.Copyright, song.Composers, song.Illustrators, song.AudioPaths, song.PreviewPaths,
                        song.PreviewStarts, song.PreviewEnds, song.BackgroundPaths, song.JacketLargePaths,
                        song.JacketSmallPaths, passed);
                    foreach (CustomChartPlan chart in passed) chart.Song = accepted;
                    songs.Add(accepted);
                }
                if (songs.Count == 0) continue;
                var acceptedPack = new CustomPackPlan(pack.Directory, pack.Config, pack.Titles, pack.Visuals, songs);
                foreach (CustomSongPlan song in songs) song.Pack = acceptedPack;
                packs.Add(acceptedPack);
            }
            cancel.ThrowIfCancellationRequested();
            return new ValidatedCustomLibrary(generation, new CustomLibraryPlan(packs), charts, diagnostics, checkedCount, rejected, accounted);
        }

        private static (byte[] bytes, string digest) ReadSource(string path, CancellationToken cancel)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length < 28 || stream.Length > 64L * 1024 * 1024)
                throw new InvalidDataException("source file is shorter than ICP1 header or exceeds 64MiB");
            byte[] data = new byte[checked((int)stream.Length)];
            int offset = 0;
            while (offset < data.Length)
            {
                cancel.ThrowIfCancellationRequested();
                int read = stream.Read(data, offset, Math.Min(65536, data.Length - offset));
                if (read == 0) throw new EndOfStreamException();
                offset += read;
            }
            string digest = Convert.ToHexString(SHA256.HashData(data));
            if (Path.GetExtension(path).Equals(".sam", StringComparison.OrdinalIgnoreCase))
                for (int i = 0; i < data.Length; i++)
                { data[i] ^= (byte)(0xA5C39E7D4B2816F0UL >> (8 * (i & 7))); CustomCompileBudget.Check(); }
            if (data[0] != 'I' || data[1] != 'C' || data[2] != 'P' || data[3] != '1')
                throw new InvalidDataException("source is not ICP1");
            uint notes = BitConverter.ToUInt32(data, 12), events = BitConverter.ToUInt32(data, 16);
            long length = checked(28L + 80L * notes + 32L * events);
            if (notes > 1_000_000 || events > 100_000 || length > data.Length)
                throw new InvalidDataException("source structural counts are invalid");
            CustomCompileBudget.Preflight(checked((int)length), notes, events);
            if (length != data.Length) Array.Resize(ref data, (int)length);
            return (data, digest);
        }
    }
}
