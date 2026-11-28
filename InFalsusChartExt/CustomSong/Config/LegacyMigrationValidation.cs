using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace InFalsusChartExt.CustomSong.Config
{
    internal static class LegacyMigrationValidation
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions {
            PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true };

        internal static void Convert(string stage, Action convert)
        {
            if (File.Exists(Path.Combine(stage, "pack.json")))
                throw new InvalidDataException("mixed legacy/new pack requires review");
            PackConfig pack = Read<PackConfig>(Path.Combine(stage, "pack_config.json"));
            var songs = new Dictionary<string, SongConfig>(StringComparer.Ordinal);
            foreach (string directory in Directory.EnumerateDirectories(stage))
            {
                string config = Path.Combine(directory, "config.json");
                if (File.Exists(Path.Combine(directory, IfConfigReader.IfFileName)))
                    throw new InvalidDataException("mixed legacy/new song requires review: " + directory);
                if (!File.Exists(config)) continue; // Extra assets are copied without modification.
                SongConfig song = Read<SongConfig>(config);
                if (song.SchemaVersion != 1 || song.Difficulties == null)
                    throw new InvalidDataException("invalid legacy song");
                var slots = new HashSet<int>();
                foreach (var item in song.Difficulties)
                {
                    if (item.Value == null || string.IsNullOrWhiteSpace(item.Value.Chart))
                        throw new InvalidDataException("legacy difficulty has no chart");
                    if (!slots.Add(Slot(item.Key)))
                        throw new InvalidDataException("duplicate difficulty aliases");
                }
                songs.Add(directory, song);
            }
            if (pack.SchemaVersion != 1 || songs.Count == 0)
                throw new InvalidDataException("legacy pack has no complete songs");
            convert(); // The existing writer may only modify this private stage.
            ValidateOutput(stage);
            if (!IfConfigReader.TryReadPack(stage, 0, out PackJsonDocument actualPack, out string error))
                throw new InvalidDataException(error);
            Equal(actualPack.Id, pack.Id, "pack id");
            Faces(actualPack.Titles, pack.Title, "pack title");
            Equal(actualPack.Artist, Optional(pack.Artist), "pack artist");
            Equal(actualPack.Description, Optional(pack.Description), "pack description");
            Equal(actualPack.StylePackSlug, First(pack.StylePackSlug, "act-4"), "pack style");
            if (actualPack.SortOrder != pack.SortOrder) throw new InvalidDataException("pack sort changed");
            foreach (var entry in songs)
            {
                if (!IfConfigReader.TryReadSong(entry.Key, out IfSongDocument actual, out error))
                    throw new InvalidDataException(error);
                SongConfig old = entry.Value;
                Equal(actual.Id, old.Id, "song id");
                Faces(actual.Titles, old.Title, "song title");
                Faces(actual.Composers, First(old.Artist, old.Title), "composer");
                Faces(actual.Illustrators, Optional(old.JacketDesigner), "illustrator");
                float start = old.Preview?.Start ?? old.PreviewStart ?? 0f;
                float end = old.Preview?.End ?? old.PreviewEnd ?? start;
                if (!float.IsFinite(start) || !float.IsFinite(end)) start = end = 0f;
                else if (end < start) end = start;
                var expected = new Dictionary<int, DifficultyConfig>();
                foreach (var item in old.Difficulties) expected.Add(Slot(item.Key), item.Value);
                for (int slot = 0; slot < 4; slot++)
                {
                    Equal(actual.AudioPaths[slot], Resolve(entry.Key, old.Audio), "audio");
                    Equal(actual.PreviewPaths[slot], Resolve(entry.Key, First(old.Preview?.Audio, old.Audio)), "preview");
                    if (actual.PreviewStarts[slot] != start || actual.PreviewEnds[slot] != end)
                        throw new InvalidDataException("preview window changed");
                    string jacket = First(old.JacketLarge, old.JacketSmall);
                    Equal(actual.JacketLargePaths[slot], Resolve(entry.Key, First(old.JacketLarge, jacket)), "large jacket");
                    Equal(actual.JacketSmallPaths[slot], Resolve(entry.Key, First(old.JacketSmall, jacket)), "small jacket");
                    if (!expected.TryGetValue(slot, out DifficultyConfig difficulty))
                    {
                        if (actual.ChartPaths[slot] != null) throw new InvalidDataException("extra difficulty");
                        continue;
                    }
                    Equal(actual.ChartPaths[slot], Resolve(entry.Key, difficulty.Chart), "chart");
                    Equal(actual.BackgroundPaths[slot], Resolve(entry.Key, First(difficulty.Background, old.Background)), "background");
                    if (actual.Ratings[slot] != difficulty.Rating) throw new InvalidDataException("rating changed");
                    string section = First(difficulty.LevelSectionIndicator,
                        difficulty.Rating > 0 ? difficulty.Rating.ToString() : "?");
                    Equal(actual.LevelSections[slot], section, "level section");
                    Faces(actual.ChartDesigners[slot], Optional(old.ChartDesigner), "chart designer");
                }
            }
        }

        internal static void ValidateOutput(string root)
        {
            if (File.Exists(Path.Combine(root, "pack_config.json")))
                throw new InvalidDataException("legacy pack conversion incomplete");
            if (!IfConfigReader.TryReadPack(root, 0, out _, out string error))
                throw new InvalidDataException(error);
            int count = 0;
            var songIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string directory in Directory.EnumerateDirectories(root))
            {
                if (File.Exists(Path.Combine(directory, "config.json")))
                    throw new InvalidDataException("legacy song conversion incomplete");
                if (!File.Exists(Path.Combine(directory, IfConfigReader.IfFileName))) continue;
                if (!IfConfigReader.TryReadSong(directory, out IfSongDocument song, out error))
                    throw new InvalidDataException(error);
                if (!songIds.Add(song.Id)) throw new InvalidDataException("duplicate song id");
                count++;
                var chartsInSong = new HashSet<string>(StringComparer.Ordinal);
                foreach (string path in song.ChartPaths)
                {
                    if (string.IsNullOrEmpty(path) || !chartsInSong.Add(path)) continue;
                    string key = Path.GetFileNameWithoutExtension(path) + ".spc";
                    if (!keys.Add(key)) throw new InvalidDataException("duplicate parser key");
                    LegacyMigrationPayload.Validate(path, key);
                }
            }
            if (count == 0) throw new InvalidDataException("pack contains no complete songs");
        }

        private static T Read<T>(string path)
        {
            using JsonDocument json = JsonDocument.Parse(File.ReadAllBytes(path),
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            CheckProperties(json.RootElement, typeof(T));
            return JsonSerializer.Deserialize<T>(json.RootElement.GetRawText(), Options);
        }

        private static void CheckProperties(JsonElement root, Type type)
        {
            if (root.ValueKind != JsonValueKind.Object) throw new InvalidDataException("legacy object required");
            var properties = new Dictionary<string, PropertyInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                properties.Add(property.Name, property);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty entry in root.EnumerateObject())
            {
                if (!seen.Add(entry.Name) || !properties.TryGetValue(entry.Name, out PropertyInfo property))
                    throw new InvalidDataException("unknown/duplicate legacy field: " + entry.Name);
                if (entry.Value.ValueKind == JsonValueKind.Null) continue;
                if (property.PropertyType == typeof(PreviewConfig)) CheckProperties(entry.Value, typeof(PreviewConfig));
                if (property.PropertyType == typeof(Dictionary<string, DifficultyConfig>))
                {
                    var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (JsonProperty difficulty in entry.Value.EnumerateObject())
                    {
                        if (!names.Add(difficulty.Name)) throw new InvalidDataException("duplicate legacy difficulty");
                        CheckProperties(difficulty.Value, typeof(DifficultyConfig));
                    }
                }
            }
        }

        private static int Slot(string key) => key.ToUpperInvariant() switch {
            "MIN" or "MINIMAL" => 0, "EVO" or "EVOLVED" => 1,
            "ULT" or "ULTIMATE" => 2, "FBD" or "FORBIDDEN" => 3,
            _ => throw new InvalidDataException("unknown legacy difficulty: " + key) };
        private static string Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
        private static string First(string a, string b) => Optional(a) ?? b;
        private static string Resolve(string root, string value) => Optional(value) == null ? null :
            CustomSongPaths.TryResolveFile(root, value, null, out string resolved, out string error)
                ? resolved : throw new InvalidDataException(error);
        private static void Equal(string actual, string expected, string label)
        {
            if (actual != expected) throw new InvalidDataException(label + " changed during migration");
        }
        private static void Faces(string[] actual, string expected, string label)
        {
            if (actual == null || actual.Length != 5 || actual.Any(x => Optional(x) != Optional(expected)))
                throw new InvalidDataException(label + " changed during migration");
        }
    }
}
