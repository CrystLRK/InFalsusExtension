using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using InFalsusChartExt.CustomSong.Discovery;

namespace InFalsusChartExt.CustomSong.Config
{
    internal sealed class IfSongDocument
    {
        internal string Id;
        internal string Copyright = string.Empty;

        internal static string ReadCopyright(JsonElement root) =>
            root.TryGetProperty("copyright", out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString() ?? string.Empty
                : string.Empty;

        internal string[] Titles;
        internal string[] Composers;
        internal string[] Illustrators;
        internal string[] AudioPaths;
        internal string[] PreviewPaths;
        internal float[] PreviewStarts;
        internal float[] PreviewEnds;
        internal string[] BackgroundPaths;
        internal CustomAnomalyMedia[] AnomalyMedia;
        internal string[] JacketLargePaths;
        internal string[] JacketSmallPaths;
        internal string[] ChartPaths;
        internal int[] Ratings;
        internal decimal?[] Constants;

        internal void ReadConstants(JsonElement root, Action<string> warn)
        {
            if (!root.TryGetProperty("constant", out var values)) return;
            if (values.ValueKind != JsonValueKind.Array ||
                values.GetArrayLength() != CustomSongSchema.DifficultyCount)
            {
                warn($"[CustomRating] Ignoring constant for {Id}: expected four slots.");
                return;
            }
            Constants = new decimal?[CustomSongSchema.DifficultyCount];
            for (int i = 0; i < Constants.Length; ++i)
            {
                var item = values[i];
                if (item.ValueKind == JsonValueKind.Null) continue;
                if (item.ValueKind == JsonValueKind.Number && item.TryGetDecimal(out decimal v) &&
                    v > 0 && decimal.Round(v, 1) == v)
                    Constants[i] = v;
                else
                    warn($"[CustomRating] Ignoring invalid constant for {Id} slot {i}.");
            }
        }
        internal string[] LevelSections;
        internal string[][] ChartDesigners;
        internal string[][] JacketDesigners;
        internal DifficultyAppearance[] DifficultyStyles;
    }

}
