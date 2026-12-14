using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
using InFalsusChartExt.CustomSong.Scores;
#if MELONLOADER
using Il2CppStr;
#elif BEPINEX
using Str;
#endif

namespace InFalsusChartExt
{
    // Only post-opt-in aggregates live here. Never seed this from custom-results or native history.
    internal static class CustomRating
    {
        private const int MaxBytes = 16 * 1024 * 1024;
        private const double Baseline = 507d / 38;
        private static string FileName => Path.Combine(PluginEnvironment.PluginDataDirectory, "custom-rating-v1.json");
        private sealed class Book
        {
            public int Version { get; set; }
            public Dictionary<string, Best> Charts { get; set; }
        }

        private sealed class Best
        {
            private ulong? _score;
            private int? _pace, _clear;
            public ulong Score { get => _score.Value; set => _score = value; }
            public int Pace { get => _pace.Value; set => _pace = value; }
            public int Clear { get => _clear.Value; set => _clear = value; }
            internal bool Complete => _score.HasValue && _pace.HasValue && _clear.HasValue;
        }
        internal readonly record struct Row(string Key, string Title, string Difficulty, decimal Constant, ulong Score, double Rating);
        internal readonly record struct Board(List<Row> Rows, double Total);

        private static string Key(CustomChartPlan chart, string digest) =>
            CustomScorePlanIndex.Key(chart.Song.Pack, chart.Song, chart) + ":" + digest;

        // Read only at a result or when opening the board. A damaged file must never become an empty book.
        private static Book Read()
        {
            using var source = OpenExisting();
            if (source == null) return new Book { Version = 1, Charts = new() };
            if (source.Length > MaxBytes) throw new InvalidDataException("Rating file too large.");
            var book = JsonSerializer.Deserialize<Book>(source);
            if (book?.Version != 1 || book.Charts == null)
                throw new InvalidDataException("Invalid rating file.");
            foreach (var item in book.Charts)
                if (string.IsNullOrEmpty(item.Key) || item.Value?.Complete != true)
                    throw new InvalidDataException("Incomplete rating record.");
            return book;
        }

        private static FileStream OpenExisting()
        {
            try { return File.OpenRead(FileName); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }

        internal static void Record(CustomChartPlan chart, string digest, ulong score, int pace, int clear)
        {
            if (!OptionsOverlay.CustomRatingEnabled || !chart.Constant.HasValue) return;
            string key = Key(chart, digest);
            var book = Read();
            book.Charts.TryGetValue(key, out var old);
            if (old != null && old.Score >= score && old.Pace >= pace && old.Clear >= clear) return;
            book.Charts[key] = new Best
            {
                Score = Math.Max(score, old?.Score ?? score),
                Pace = Math.Max(pace, old?.Pace ?? pace),
                Clear = Math.Max(clear, old?.Clear ?? clear)
            };
            string path = FileName;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    JsonSerializer.Serialize(output, book);
                    if (output.Length > MaxBytes) throw new InvalidDataException("Rating file too large.");
                    output.Flush(true);
                }
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        private static double Rate(decimal constant, Best best)
        {
            double score = best.Score;
            double basis = Baseline + .8 * ((double)constant - Baseline)
                + Math.Clamp((score - 95000000) / 2500000, -2, 2);
            double quality = Math.Clamp(.2 + .8 * (score - 90000000) / 5000000, .2, 1);
            if (best.Pace >= 0)
            {
                double k = best.Clear >= 4 ? .05 : best.Clear == 3 ? .03 : .01;
                return (basis + best.Pace * k) * quality;
            }
            double n = -(double)best.Pace;
            return basis * Math.Max(.1, 1 + Math.Floor(-n * (n + 1) / 2 / 1.2) / 100) * quality;
        }

        internal static Board Snapshot()
        {
            var rows = new List<Row>();
            if (!OptionsOverlay.CustomRatingEnabled) return new Board(rows, 0);
            var active = CustomSongRuntime.Generations.Active;
            if (active == null || active.Retired) return new Board(rows, 0);
            var book = Read();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            int language = CustomSongSchema.LanguageIndex((int)Strings.GetCurrentLocalization());
            foreach (var pack in active.Library.Plan.Packs)
            foreach (var song in pack.Songs)
            foreach (var chart in song.Charts)
            {
                if (chart.Constant is not decimal constant ||
                    !active.Library.TryGet(chart.LogicalChartKey, out var blueprint)) continue;
                string key = Key(chart, blueprint.SourceDigest);
                if (!book.Charts.TryGetValue(key, out var best) || !seen.Add(key)) continue;
                rows.Add(new Row(key, song.Title(language), CustomScorePlanIndex.DifficultyName(chart.Difficulty),
                    constant, best.Score, Rate(constant, best)));
            }
            rows.Sort((a, b) => a.Rating != b.Rating ? b.Rating.CompareTo(a.Rating)
                : string.CompareOrdinal(a.Key, b.Key));
            if (rows.Count > 30) rows.RemoveRange(30, rows.Count - 30);
            double sum = 0;
            int weights = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                int weight = i == 0 ? 4 : i < 6 ? 2 : 1;
                sum += rows[i].Rating * weight;
                weights += weight;
            }
            return new Board(rows, weights == 0 ? 0 : sum / weights);
        }
    }
}
