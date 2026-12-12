using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace InFalsusChartExt
{
    internal readonly record struct PlaybackRange(double StartMs, double EndMs)
    {
        internal bool Fits(double durationMs) =>
            double.IsFinite(StartMs) && double.IsFinite(EndMs) && double.IsFinite(durationMs) &&
            StartMs >= 0d && StartMs < EndMs && EndMs <= durationMs;

        internal bool IncludesWhole(double head, double tail) => Contains(head) && tail <= EndMs;

        internal bool Contains(double timeMs) => timeMs >= StartMs && timeMs < EndMs;
    }

    internal sealed class PlaybackRanges
    {
        internal readonly record struct ChartKey(ReplaySongSource Source, string SongId, byte Slot, string ChartSha256)
        {
            internal static ChartKey From(ReplayTarget target) =>
                new(target.Source, target.SongId, target.DifficultySlot, target.Version.ChartSha256?.ToUpperInvariant());
        }

        internal readonly record struct Entry(ChartKey Chart, string Name, PlaybackRange Range, decimal Rate = 1m);
        private sealed class Document
        {
            public int Version { get; set; } = 2;
            public List<Entry> Ranges { get; set; } = new();
        }
        private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
        private readonly string _path;
        private readonly object _sync = new();

        internal static PlaybackRanges Shared { get; } =
            new(Path.Combine(PluginEnvironment.PluginDataDirectory, "playback-ranges.json"));

        internal PlaybackRanges(string path) => _path = path;

        internal Entry[] Read(ChartKey chart)
        {
            lock (_sync)
                return ReadDocument().Ranges.Where(entry => entry.Chart == chart)
                    .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        internal void Save(ChartKey chart, string name, PlaybackRange range, decimal rate = 1m)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(chart.SongId) || string.IsNullOrEmpty(chart.ChartSha256) ||
                rate < .2m || string.IsNullOrEmpty(name) || name.Any(char.IsControl) || !range.Fits(range.EndMs))
                throw new ArgumentException("Invalid chart, range name or boundaries.");

            lock (_sync)
            {
                var document = ReadDocument();
                int prior = document.Ranges.FindIndex(entry => entry.Chart == chart &&
                    string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase));
                var updated = new Entry(chart, name, range, rate);
                if (prior < 0)
                    document.Ranges.Add(updated);
                else
                    document.Ranges[prior] = updated;

                string directory = Path.GetDirectoryName(_path);
                Directory.CreateDirectory(directory);
                string temporary = Path.Combine(directory, ".playback-ranges-" + Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        JsonSerializer.Serialize(stream, document, Json);
                        stream.Flush(flushToDisk: true);
                    }
                    File.Move(temporary, _path, overwrite: true);
                }
                finally
                {
                    File.Delete(temporary);
                }
            }
        }

        private Document ReadDocument()
        {
            try
            {
                using var stream = File.OpenRead(_path);
                var document = JsonSerializer.Deserialize<Document>(stream, Json);
                if (document?.Version is not (1 or 2) || document.Ranges == null ||
                    document.Ranges.Any(entry => string.IsNullOrWhiteSpace(entry.Name) ||
                        string.IsNullOrEmpty(entry.Chart.SongId) || string.IsNullOrEmpty(entry.Chart.ChartSha256) ||
                        document.Version == 2 && entry.Rate < .2m || !entry.Range.Fits(entry.Range.EndMs)))
                    throw new InvalidDataException("Playback ranges use an invalid or unsupported format.");
                if (document.Version == 1)
                {
                    document.Ranges = document.Ranges.ConvertAll(entry => entry with { Rate = 1m });
                    document.Version = 2;
                }
                return document;
            }
            catch (FileNotFoundException) { return new Document(); }
            catch (DirectoryNotFoundException) { return new Document(); }
        }
    }
}
