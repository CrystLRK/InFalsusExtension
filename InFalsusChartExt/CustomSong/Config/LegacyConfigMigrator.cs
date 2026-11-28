using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace InFalsusChartExt.CustomSong.Config
{
    internal static class LegacyConfigMigrator
    {
        private const int MigrationSchema = 1;
        private const int DifficultyCount = 4;
        private const int LanguageCount = 5;

        private static readonly Dictionary<string, int> DifficultySlots =
            new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase)
            {
                ["MIN"] = 0,
                ["MINIMAL"] = 0,
                ["EVO"] = 1,
                ["EVOLVED"] = 1,
                ["ULT"] = 2,
                ["ULTIMATE"] = 2,
                ["FBD"] = 3,
                ["FORBIDDEN"] = 3,
            };

        private static readonly JsonDocumentOptions JsonOptions =
            new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            };

        private static readonly object Gate = new object();
        private static bool _attempted;

        internal static void EnsureMigrated(out string report)
            => EnsureMigrated(out report, null);

        internal static void EnsureMigrated(
            out string report,
            Action<string> progress)
        {
            lock (Gate)
            {
                EnsureMigratedCore(out report, progress);
            }
        }

        private static void EnsureMigratedCore(
            out string report,
            Action<string> progress)
        {
            report = null;
            if (_attempted)
                return;
            _attempted = true;

            var lines = new List<string>();
            string root = CustomSongPaths.ChartsRoot;
            string legacy = CustomSongPaths.LegacyChartsRoot;
            try
            {
                Directory.CreateDirectory(root);
                var transaction = new LegacyMigrationTransaction(
                    root, legacy,
                    stage => ConvertStagedPack(stage, lines),
                    LegacyMigrationValidation.ValidateOutput, lines);
                var mappings = new List<PackMapping>();
                foreach (string target in transaction.Run(progress))
                {
                    PackMapping mapping = ReadPackMapping(target, null);
                    if (mapping is not null) mappings.Add(mapping);
                }
                if (mappings.Count > 0)
                {
                    try { WriteMigrationMarker(mappings, lines); }
                    catch (Exception ex) { lines.Add("migration summary warning: " + ex.Message); }
                }
            }
            catch (Exception exception)
            {
                lines.Add("migration failed: " + exception);
                ChartExtMod.Log.Error(
                    "[CustomSong] legacy config migration failed: " +
                    exception);
            }

            if (lines.Count > 0)
            {
                report = string.Join(Environment.NewLine, lines);
                ChartExtMod.Log.Msg(
                    "[CustomSong] migration:\n" + report);
            }
        }

        internal static void ConvertStagedPack(string stage, List<string> lines)
        {
            LegacyMigrationValidation.Convert(stage, () =>
            {
                PackConfig pack = ReadLegacyJson<PackConfig>(
                    Path.Combine(stage, "pack_config.json"), "pack_config.json");
                if (string.IsNullOrWhiteSpace(pack.Id) || string.IsNullOrWhiteSpace(pack.Title))
                    throw new InvalidDataException("legacy pack identity is missing");
                ConvertPackInPlace(stage, pack, lines);
            });
        }

        private static PackMapping ConvertPackInPlace(
            string targetDirectory,
            PackConfig pack,
            List<string> lines)
        {
            string folderName = Path.GetFileName(targetDirectory);
            string jacket = FindPackJacket(targetDirectory);
            WritePackJson(
                Path.Combine(
                    targetDirectory,
                    IfConfigReader.PackFileName),
                pack,
                jacket is null
                    ? null
                    : Path.GetFileName(jacket));

            var songMappings = new List<SongMapping>();
            foreach (string songDirectory in Directory
                         .EnumerateDirectories(targetDirectory)
                         .OrderByOrdinal())
            {
                string songName = Path.GetFileName(songDirectory);
                string ifPath = Path.Combine(
                    songDirectory, IfConfigReader.IfFileName);
                if (File.Exists(ifPath))
                {
                    SongConfig existing = TryReadLegacyJson<SongConfig>(
                        Path.Combine(songDirectory, "config.json"));
                    songMappings.Add(new SongMapping
                    {
                        Folder = songName,
                        OldId = existing?.Id,
                        NewId = existing?.Id,
                    });
                    continue;
                }

                string songConfig = Path.Combine(
                    songDirectory, "config.json");
                if (!File.Exists(songConfig))
                {
                    lines.Add(
                        $"legacy song skipped '{folderName}/{songName}': " +
                        "config.json is missing");
                    continue;
                }

                try
                {
                    SongConfig song = ReadLegacyJson<SongConfig>(
                        songConfig, "config.json");
                    ValidateSong(song, songDirectory);
                    WriteSongIf(ifPath, song);
                    File.Delete(songConfig);
                    songMappings.Add(new SongMapping
                    {
                        Folder = songName,
                        OldId = song.Id,
                        NewId = song.Id,
                    });
                }
                catch (Exception exception)
                {
                    lines.Add(
                        $"legacy song failed " +
                        $"'{folderName}/{songName}': " +
                        exception.Message);
                }
            }

            bool allConverted = true;
            foreach (string songDirectory in Directory
                         .EnumerateDirectories(targetDirectory))
            {
                if (!File.Exists(Path.Combine(
                        songDirectory, "config.json")))
                    continue;
                if (File.Exists(Path.Combine(
                        songDirectory,
                        IfConfigReader.IfFileName)))
                    continue;
                allConverted = false;
                break;
            }
            if (allConverted)
            {
                string packConfig = Path.Combine(
                    targetDirectory, "pack_config.json");
                if (File.Exists(packConfig))
                    File.Delete(packConfig);
            }

            if (songMappings.Count == 0)
            {
                lines.Add(
                    $"legacy pack '{folderName}' produced no song; " +
                    "pack.json kept for manual review");
            }
            return new PackMapping
            {
                Folder = folderName,
                OldId = pack.Id,
                NewId = pack.Id,
                Songs = songMappings,
            };
        }

        private static void ValidateSong(
            SongConfig song,
            string directory)
        {
            if (song.SchemaVersion != 1 ||
                string.IsNullOrWhiteSpace(song.Id) ||
                string.IsNullOrWhiteSpace(song.Title) ||
                string.IsNullOrWhiteSpace(song.Audio) ||
                song.Difficulties is null ||
                song.Difficulties.Count == 0)
            {
                throw new InvalidDataException(
                    "config.json is invalid");
            }

            ValidateLegacyPath(
                directory,
                song.Audio,
                CustomSongPaths.IsAudioPathValid,
                "audio");
            ValidateLegacyPath(
                directory,
                song.Preview?.Audio,
                CustomSongPaths.IsAudioPathValid,
                "preview audio");
            ValidateLegacyPath(
                directory,
                song.JacketLarge,
                CustomSongPaths.IsJacketPathValid,
                "jacketLarge");
            ValidateLegacyPath(
                directory,
                song.JacketSmall,
                CustomSongPaths.IsJacketPathValid,
                "jacketSmall");
            ValidateLegacyPath(
                directory,
                song.Background,
                CustomSongPaths.IsBackgroundPathValid,
                "background");
            foreach (KeyValuePair<string, DifficultyConfig> item
                     in song.Difficulties)
            {
                if (item.Value is null)
                    continue;
                ValidateLegacyPath(
                    directory,
                    item.Value.Chart,
                    CustomSongPaths.IsChartPathValid,
                    item.Key + " chart");
                ValidateLegacyPath(
                    directory,
                    item.Value.Background,
                    CustomSongPaths.IsBackgroundPathValid,
                    item.Key + " background");
            }
        }

        private static T TryReadLegacyJson<T>(string path)
            where T : class
        {
            if (!File.Exists(path))
                return null;
            try
            {
                return ReadLegacyJson<T>(path, "config.json");
            }
            catch
            {
                return null;
            }
        }

        private static void WritePackJson(
            string path,
            PackConfig pack,
            string jacketFile)
        {
            WriteAtomically(path, writer =>
            {
                writer.WriteStartObject();
                writer.WriteNumber("schemaVersion", 1);
                writer.WriteString("id", pack.Id);
                WriteLanguageArray(
                    writer, "name", pack.Title);
                if (!string.IsNullOrWhiteSpace(pack.Artist))
                    writer.WriteString("artist", pack.Artist);
                if (!string.IsNullOrWhiteSpace(pack.Description))
                    writer.WriteString(
                        "description", pack.Description);
                writer.WriteString(
                    "stylePackSlug",
                    string.IsNullOrWhiteSpace(pack.StylePackSlug)
                        ? "act-4"
                        : pack.StylePackSlug);
                writer.WriteNumber("sortOrder", pack.SortOrder);
                if (!string.IsNullOrWhiteSpace(jacketFile))
                {
                    writer.WritePropertyName("visuals");
                    writer.WriteStartObject();
                    writer.WriteString(
                        "songSelect",
                        ToJsonPath(jacketFile));
                    writer.WriteString(
                        "songSelectHover",
                        ToJsonPath(jacketFile));
                    writer.WriteEndObject();
                }
                writer.WriteEndObject();
            }, overwrite: true);
        }

        private static void WriteSongIf(
            string path,
            SongConfig song)
        {
            string jacket = FirstNonEmpty(
                song.JacketLarge, song.JacketSmall);
            string jacketLarge = FirstNonEmpty(
                song.JacketLarge, jacket);
            string jacketSmall = FirstNonEmpty(
                song.JacketSmall, jacket);
            string previewAudio = FirstNonEmpty(
                song.Preview?.Audio, song.Audio);
            float previewStart =
                song.Preview?.Start ??
                song.PreviewStart ??
                0f;
            float previewEnd =
                song.Preview?.End ??
                song.PreviewEnd ??
                previewStart;
            if (!float.IsFinite(previewStart) ||
                !float.IsFinite(previewEnd))
            {
                previewStart = 0f;
                previewEnd = 0f;
            }
            else if (previewEnd < previewStart)
            {
                previewEnd = previewStart;
            }

            var charts = new string[DifficultyCount];
            var ratings = new int?[DifficultyCount];
            var levelSections = new string[DifficultyCount];
            var charters = new string[DifficultyCount];
            var backgrounds = new string[DifficultyCount];
            var indicator = new string[DifficultyCount];
            foreach (KeyValuePair<string, DifficultyConfig> item
                     in song.Difficulties)
            {
                if (item.Value is null ||
                    string.IsNullOrWhiteSpace(item.Value.Chart))
                    continue;
                if (!DifficultySlots.TryGetValue(
                        item.Key, out int slot))
                {
                    throw new InvalidDataException(
                        $"unknown difficulty '{item.Key}'");
                }
                charts[slot] = item.Value.Chart;
                ratings[slot] = item.Value.Rating;
                charters[slot] = song.ChartDesigner;
                backgrounds[slot] = FirstNonEmpty(
                    item.Value.Background,
                    song.Background);
                indicator[slot] =
                    item.Value.LevelSectionIndicator;
                levelSections[slot] = string.IsNullOrWhiteSpace(
                    item.Value.LevelSectionIndicator)
                    ? (item.Value.Rating > 0
                        ? item.Value.Rating.ToString()
                        : "?")
                    : item.Value.LevelSectionIndicator;
            }

            WriteAtomically(path, writer =>
            {
                writer.WriteStartObject();
                writer.WriteNumber("schemaVersion", 1);
                writer.WriteString("id", song.Id);
                WriteLanguageArray(
                    writer, "name", song.Title);
                WriteLanguageArray(
                    writer,
                    "composer",
                    FirstNonEmpty(song.Artist, song.Title));
                if (!string.IsNullOrWhiteSpace(
                        song.JacketDesigner))
                {
                    WriteLanguageArray(
                        writer,
                        "illust",
                        song.JacketDesigner);
                }
                WriteDifficultyArray(
                    writer, "song", song.Audio);
                WriteDifficultyArray(
                    writer, "preview_audio", previewAudio);
                WritePreviewWindows(
                    writer, previewStart, previewEnd);
                if (!string.IsNullOrWhiteSpace(jacket))
                {
                    WriteDifficultyArray(
                        writer, "jacket", jacket);
                    WriteDifficultyArray(
                        writer, "jacket_large", jacketLarge);
                    WriteDifficultyArray(
                        writer, "jacket_small", jacketSmall);
                }
                WriteNullableDifficultyArray(
                    writer, "background", backgrounds);
                WriteNullableDifficultyArray(
                    writer, "chart", charts);
                WriteNullableDifficultyArray(
                    writer, "charter", charters);
                WriteLevelArray(writer, "lv", ratings);
                WriteNullableDifficultyArray(
                    writer, "sp", indicator);
                WriteNullableDifficultyArray(
                    writer,
                    "level_section_indicator",
                    levelSections);
                writer.WriteEndObject();
            });
        }

        private static void WritePreviewWindows(
            Utf8JsonWriter writer,
            float start,
            float end)
        {
            writer.WritePropertyName("preview_seconds");
            writer.WriteStartArray();
            for (int i = 0; i < DifficultyCount; i++)
            {
                writer.WriteStartArray();
                writer.WriteNumberValue(start);
                writer.WriteNumberValue(end);
                writer.WriteEndArray();
            }
            writer.WriteEndArray();
        }

        private static void WriteLanguageArray(
            Utf8JsonWriter writer,
            string key,
            string value)
        {
            writer.WritePropertyName(key);
            writer.WriteStartArray();
            for (int i = 0; i < LanguageCount; i++)
                writer.WriteStringValue(value ?? string.Empty);
            writer.WriteEndArray();
        }

        private static void WriteDifficultyArray(
            Utf8JsonWriter writer,
            string key,
            string value)
        {
            writer.WritePropertyName(key);
            writer.WriteStartArray();
            for (int i = 0; i < DifficultyCount; i++)
                writer.WriteStringValue(value ?? string.Empty);
            writer.WriteEndArray();
        }

        private static void WriteNullableDifficultyArray(
            Utf8JsonWriter writer,
            string key,
            string[] values)
        {
            writer.WritePropertyName(key);
            writer.WriteStartArray();
            for (int i = 0; i < DifficultyCount; i++)
            {
                string value = values?[i];
                if (string.IsNullOrWhiteSpace(value))
                    writer.WriteNullValue();
                else
                    writer.WriteStringValue(ToJsonPath(value));
            }
            writer.WriteEndArray();
        }

        private static void WriteLevelArray(
            Utf8JsonWriter writer,
            string key,
            int?[] values)
        {
            writer.WritePropertyName(key);
            writer.WriteStartArray();
            for (int i = 0; i < DifficultyCount; i++)
            {
                if (values[i].HasValue)
                    writer.WriteNumberValue(values[i].Value);
                else
                    writer.WriteNullValue();
            }
            writer.WriteEndArray();
        }

        private static string ToJsonPath(string value) =>
            (value ?? string.Empty)
                .Replace('\\', '/');

        private static void ValidateLegacyPath(
            string directory,
            string configured,
            Func<string, bool> allowed,
            string label)
        {
            if (string.IsNullOrWhiteSpace(configured))
                return;
            if (!CustomSongPaths.TryResolveFile(
                    directory,
                    configured,
                    null,
                    out string resolved,
                    out string error))
            {
                throw new InvalidDataException(
                    label + ": " + error);
            }
            if (allowed is not null && !allowed(resolved))
            {
                throw new InvalidDataException(
                    label + ": unsupported extension '" +
                    Path.GetExtension(resolved) + "'");
            }
        }

        private static string FirstNonEmpty(
            params string[] values)
        {
            for (int i = 0; i < values.Length; i++)
                if (!string.IsNullOrWhiteSpace(values[i]))
                    return values[i];
            return null;
        }

        private static string FindPackJacket(string directory)
        {
            foreach (string name in new[]
                     {
                         "pack_jacket.png",
                         "pack_jacket.jpg",
                         "pack_jacket.jpeg",
                     })
            {
                string path = Path.Combine(directory, name);
                if (File.Exists(path))
                    return path;
            }
            return null;
        }

        private static T ReadLegacyJson<T>(
            string path,
            string label)
            where T : class
        {
            byte[] bytes = File.ReadAllBytes(path);
            try
            {
                T value = JsonSerializer.Deserialize<T>(
                    new ReadOnlySpan<byte>(bytes),
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        ReadCommentHandling =
                            JsonCommentHandling.Skip,
                        AllowTrailingCommas = true,
                    });
                return value ?? throw new InvalidDataException(
                    label + " is empty");
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException(
                    label + " is invalid JSON: " +
                    exception.Message,
                    exception);
            }
        }

        private static void WriteAtomically(
            string path,
            Action<Utf8JsonWriter> write,
            bool overwrite = false)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            string temporary = path + ".tmp-" +
                Guid.NewGuid().ToString("N");
            try
            {
                using (var stream = new FileStream(
                           temporary,
                           FileMode.CreateNew,
                           FileAccess.Write,
                           FileShare.None))
                using (var writer = new Utf8JsonWriter(
                           stream,
                           new JsonWriterOptions
                           {
                               Indented = true,
                           }))
                {
                    write(writer);
                    writer.Flush();
                    stream.Flush(true);
                }
                File.Move(temporary, path, overwrite);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        private static PackMapping ReadPackMapping(
            string targetDirectory,
            string fallbackId)
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(
                    File.ReadAllBytes(Path.Combine(
                        targetDirectory,
                        IfConfigReader.PackFileName)),
                    JsonOptions);
                string id = fallbackId;
                if (document.RootElement.TryGetProperty(
                        "id",
                        out JsonElement value) &&
                    value.ValueKind == JsonValueKind.String)
                    id = value.GetString();
                return new PackMapping
                {
                    Folder = Path.GetFileName(targetDirectory),
                    OldId = fallbackId,
                    NewId = id,
                    Songs = ReadSongMappings(targetDirectory),
                };
            }
            catch
            {
                return null;
            }
        }

        private static List<SongMapping> ReadSongMappings(string targetDirectory)
        {
            var result = new List<SongMapping>();
            foreach (string directory in Directory.EnumerateDirectories(targetDirectory).OrderByOrdinal())
            {
                if (IfConfigReader.TryReadSong(directory, out IfSongDocument song, out _))
                    result.Add(new SongMapping { Folder = Path.GetFileName(directory),
                        OldId = song.Id, NewId = song.Id });
            }
            return result;
        }

        private static void WriteMigrationMarker(
            List<PackMapping> packs,
            List<string> lines)
        {
            string path = CustomSongPaths.MigrationMarkerPath;
            WriteAtomically(path, writer =>
            {
                writer.WriteStartObject();
                writer.WriteNumber("schemaVersion", MigrationSchema);
                writer.WriteString(
                    "createdUtc",
                    DateTime.UtcNow.ToString("O"));
                writer.WriteString(
                    "legacyRoot",
                    CustomSongPaths.LegacyChartsRoot);
                writer.WritePropertyName("packs");
                writer.WriteStartArray();
                foreach (PackMapping pack in packs)
                {
                    writer.WriteStartObject();
                    writer.WriteString("folder", pack.Folder);
                    writer.WriteString("oldId", pack.OldId);
                    writer.WriteString("newId", pack.NewId);
                    writer.WritePropertyName("songs");
                    writer.WriteStartArray();
                    foreach (SongMapping song in pack.Songs)
                    {
                        writer.WriteStartObject();
                        writer.WriteString("folder", song.Folder);
                        writer.WriteString("oldId", song.OldId);
                        writer.WriteString("newId", song.NewId);
                        writer.WriteEndObject();
                    }
                    writer.WriteEndArray();
                    writer.WriteEndObject();
                }
                writer.WriteEndArray();
                writer.WriteEndObject();
            }, overwrite: true);
            lines.Add(
                $"migration marker written with {packs.Count} pack(s)");
        }

        private sealed class PackMapping
        {
            internal string Folder;
            internal string OldId;
            internal string NewId;
            internal List<SongMapping> Songs;
        }

        private sealed class SongMapping
        {
            internal string Folder;
            internal string OldId;
            internal string NewId;
        }
    }

    internal static class LegacyMigrationOrdering
    {
        internal static IEnumerable<string> OrderByOrdinal(
            this IEnumerable<string> values)
        {
            var list = new List<string>(values);
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }
    }
}
