using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace InFalsusChartExt
{
    internal sealed class NativeAbiProfile
    {
        private readonly Dictionary<string, JsonElement> _sections;

        internal string Id { get; }
        internal string Kind { get; }
        internal string GameAssemblySha256 { get; }
        internal string MetadataSha256 { get; }
        internal NativeCapability Capabilities { get; }
        internal VerifiedFeature VerifiedFeatures { get; }
        internal JsonElement Root { get; }
        internal NativePresentationProfile Presentation { get; }
        internal NativeCapacityScannerProfile CapacityScanner { get; }
        internal IReadOnlyDictionary<string, NativePatchTargetProfile>
            PatchTargets { get; }

        internal NativeAbiProfile(
            string id,
            string kind,
            string gameAssemblySha256,
            string metadataSha256,
            NativeCapability capabilities,
            VerifiedFeature verifiedFeatures,
            JsonElement root)
        {
            Id = id;
            Kind = kind;
            GameAssemblySha256 = gameAssemblySha256;
            MetadataSha256 = metadataSha256;
            Capabilities = capabilities;
            VerifiedFeatures = verifiedFeatures;
            Root = root;
            _sections = new Dictionary<string, JsonElement>(
                StringComparer.OrdinalIgnoreCase);
            foreach (JsonProperty property in root.EnumerateObject())
                _sections[property.Name] = property.Value;
            Presentation = new NativePresentationProfile(
                Section("Presentation"));
            CapacityScanner = new NativeCapacityScannerProfile(
                Section("CapacityScanner"));
            var targets =
                new Dictionary<string, NativePatchTargetProfile>(
                    StringComparer.OrdinalIgnoreCase);
            JsonElement targetRoot = Section("PatchTargets");
            foreach (JsonProperty property in
                     targetRoot.EnumerateObject())
            {
                if (property.Value.ValueKind != JsonValueKind.Object)
                {
                    throw new InvalidDataException(
                        $"PatchTargets.{property.Name} must be an object");
                }
                if (!targets.TryAdd(property.Name, new NativePatchTargetProfile(
                        property.Name, property.Value)))
                    throw new InvalidDataException("Duplicate patch target: " + property.Name);
            }
            PatchTargets = targets;
        }

        internal int Int(string section, string key)
        {
            JsonElement value = Get(section, key);
            if (value.ValueKind == JsonValueKind.Number &&
                value.TryGetInt32(out int number))
            {
                return number;
            }
            if (value.ValueKind == JsonValueKind.String &&
                value.GetString() is string text &&
                TryParseInteger(text, out number))
            {
                return number;
            }
            throw new InvalidDataException(
                $"native profile {section}.{key} is not an integer");
        }

        internal string String(string section, string key)
        {
            JsonElement value = Get(section, key);
            if (value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidDataException(
                    $"native profile {section}.{key} is not a string");
            }
            return value.GetString();
        }

        internal string[] StringArray(string section, string key)
        {
            JsonElement value = Get(section, key);
            if (value.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException(
                    $"native profile {section}.{key} is not an array");
            }
            return value.EnumerateArray()
                .Select(item => item.GetString())
                .ToArray();
        }

        internal JsonElement Get(string section, string key)
        {
            if (!_sections.TryGetValue(
                    section, out JsonElement objectValue) ||
                objectValue.ValueKind != JsonValueKind.Object ||
                !objectValue.TryGetProperty(
                    key, out JsonElement value))
            {
                throw new InvalidDataException(
                    $"native profile is missing {section}.{key}");
            }
            return value;
        }

        private JsonElement Section(string section)
        {
            if (!_sections.TryGetValue(
                    section, out JsonElement value) ||
                value.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException(
                    "native profile is missing section " + section);
            }
            return value;
        }

        private static bool TryParseInteger(
            string text,
            out int value)
        {
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return int.TryParse(
                    text.Substring(2),
                    System.Globalization.NumberStyles.HexNumber,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out value);
            return int.TryParse(
                text,
                System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture,
                out value);
        }
    }

    internal static class NativeAbiProfileStore
    {
        private static readonly JsonSerializerOptions JsonOptions =
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            };

        internal static NativeAbiProfile Selected { get; private set; }
        internal static string Error => Selected == null ? "No bound profile" : null;

        internal static void Activate(string gameHash, string metadataHash, byte[] snapshot)
        {
            if (Selected != null) throw new InvalidOperationException("Profile already bound");
            var document = JsonSerializer.Deserialize<ProfileDocument>(snapshot, JsonOptions);
            if (document == null || document.SchemaVersion != 2 ||
                !HashEquals(document.GameAssemblySha256, gameHash) ||
                !HashEquals(document.MetadataSha256, metadataHash))
                throw new InvalidDataException("Profile snapshot mismatch");
            Selected = new NativeAbiProfile(document.Id, document.Kind, gameHash, metadataHash,
                NativeCapabilityParser.Parse(document.Capabilities),
                ParseFeatures(document.VerifiedFeatures), document.Root);
        }

        private static VerifiedFeature ParseFeatures(string[] names)
        {
            VerifiedFeature result = VerifiedFeature.None;
            if (names == null) return result;
            foreach (string name in names)
            {
                // Enum.Parse alone also accepts numbers and comma-separated lists.
                if (name == null || !Enum.IsDefined(typeof(VerifiedFeature), name))
                    throw new InvalidDataException("unknown verified feature '" + name + "'");
                result |= Enum.Parse<VerifiedFeature>(name);
            }
            return result;
        }

        private static bool HashEquals(
            string actual,
            string expected) =>
            !string.IsNullOrWhiteSpace(actual) &&
            !string.IsNullOrWhiteSpace(expected) &&
            string.Equals(
                actual,
                expected,
                StringComparison.OrdinalIgnoreCase);

        private sealed class ProfileDocument
        {
            public int SchemaVersion { get; set; }
            public string Id { get; set; }
            public string Kind { get; set; }
            public string GameAssemblySha256 { get; set; }
            public string MetadataSha256 { get; set; }
            public string[] Capabilities { get; set; }
            public string[] VerifiedFeatures { get; set; }

            [System.Text.Json.Serialization.JsonExtensionData]
            public Dictionary<string, JsonElement> ExtensionData { get; set; }

            internal JsonElement Root
            {
                get
                {
                    var dictionary =
                        new Dictionary<string, object>(
                            StringComparer.OrdinalIgnoreCase);
                    if (ExtensionData is not null)
                    {
                        foreach (KeyValuePair<string, JsonElement> item
                                 in ExtensionData)
                        {
                            dictionary[item.Key] = item.Value;
                        }
                    }
                    string json = JsonSerializer.Serialize(dictionary);
                    using JsonDocument document =
                        JsonDocument.Parse(json);
                    return document.RootElement.Clone();
                }
            }
        }
    }
}
