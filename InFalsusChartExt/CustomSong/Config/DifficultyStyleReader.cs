using System;
using System.Globalization;
using System.Text.Json;
using InFalsusChartExt.CustomSong.Discovery;

namespace InFalsusChartExt.CustomSong.Config
{
    internal static class DifficultyStyleReader
    {
        private static readonly string[] Slots = { "MIN", "EVO", "ULT", "FBD" };

        internal static DifficultyAppearance[] Read(JsonElement root, string song, Action<string> warn)
        {
            if (!root.TryGetProperty("difficulty_style", out var styles) || styles.ValueKind == JsonValueKind.Null)
                return null;
            if (styles.ValueKind != JsonValueKind.Array || styles.GetArrayLength() != Slots.Length)
            {
                Warn(warn, song, "MIN/EVO/ULT/FBD", "expected a four-slot array");
                return null;
            }

            var result = new DifficultyAppearance[Slots.Length];
            for (int i = 0; i < result.Length; i++)
            {
                var entry = styles[i];
                if (entry.ValueKind == JsonValueKind.Null) continue;
                string slot = Slots[i];
                if (entry.ValueKind != JsonValueKind.Object)
                {
                    Warn(warn, song, slot, "expected null or an object");
                    continue;
                }

                var name = ReadText(entry, "name", song, slot, warn);
                var shortName = ReadText(entry, "short_name", song, slot, warn);
                DifficultyTitleRgb? color = null;
                if (entry.TryGetProperty("color", out var colorLeaf) && colorLeaf.ValueKind != JsonValueKind.Null)
                {
                    if (colorLeaf.ValueKind == JsonValueKind.String && TryRgb(colorLeaf.GetString(), out var rgb))
                        color = rgb;
                    else
                        Warn(warn, song, slot, "color expects #RRGGBB");
                }
                if (name != null || shortName != null || color.HasValue)
                    result[i] = DifficultyAppearance.FromFaces(name, shortName, color);
            }
            return result;
        }

        private static string[] ReadText(JsonElement entry, string field, string song, string slot, Action<string> warn)
        {
            if (!entry.TryGetProperty(field, out var leaf) || leaf.ValueKind == JsonValueKind.Null)
                return null;
            var faces = new string[CustomSongSchema.LanguageCount];
            if (leaf.ValueKind == JsonValueKind.String && DifficultyAppearance.IsSingleLine(leaf.GetString()))
            {
                Array.Fill(faces, leaf.GetString());
                return faces;
            }
            if (leaf.ValueKind == JsonValueKind.Object)
            {
                bool any = false;
                foreach (var face in leaf.EnumerateObject())
                {
                    int language = CustomSongSchema.LanguageIndex(face.Name);
                    if (language < 0 || face.Value.ValueKind == JsonValueKind.Null) continue;
                    if (face.Value.ValueKind == JsonValueKind.String &&
                        DifficultyAppearance.IsSingleLine(face.Value.GetString()))
                    {
                        faces[language] = face.Value.GetString();
                        any = true;
                    }
                    else
                        Warn(warn, song, slot, field + "." + CustomSongSchema.LanguageKeys[language] + " expects a single line");
                }
                return any ? faces : null;
            }
            Warn(warn, song, slot, field + " expects a single line or a language object");
            return null;
        }

        private static bool TryRgb(string text, out DifficultyTitleRgb color)
        {
            color = default;
            if (text == null || text.Length != 7 || text[0] != '#' ||
                !uint.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint value))
                return false;
            color = new DifficultyTitleRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
            return true;
        }

        private static void Warn(Action<string> warn, string song, string slot, string detail) =>
            warn("[CustomSong] " + song + " difficulty_style " + slot + ": " + detail);
    }
}
