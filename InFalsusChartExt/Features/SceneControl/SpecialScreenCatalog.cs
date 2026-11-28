using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace InFalsusChartExt
{
    /// <summary>Versioned resource/parameter contracts; IDs 1..10 retain their identity.</summary>
    internal static class SpecialScreenCatalog
    {
        internal sealed class Parameter
        {
            internal string Property, Kind;
            internal int Component;
            internal float Default, Min = float.NegativeInfinity, Max = float.PositiveInfinity;
            internal bool Discrete;
        }

        internal sealed class Effect
        {
            internal int Id;
            internal string Name, Family, Channel, Keyword;
            internal Parameter[] Parameters;
            internal string[] ExclusiveKeywords, AlsoBackgroundProperties;
            internal bool UsesBackground => Channel == "background" || AlsoBackgroundProperties.Length != 0;
        }

        internal sealed class MaterialSource
        {
            internal string Member, Shader;
            internal string[] Keywords;
        }

        internal sealed class Bundle
        {
            internal string File, Hash;
        }

        internal sealed class Family
        {
            internal string Name, AssetKey, BackgroundPrefab;
            internal MaterialSource Background, Post;
            internal Bundle[] Bundles;
        }

        internal static readonly Dictionary<int, Effect> Effects = new Dictionary<int, Effect>();
        internal static readonly Dictionary<string, Family> Families = new Dictionary<string, Family>(StringComparer.Ordinal);
        internal static readonly string GameAssemblySha256;
        internal static readonly string AddressablesCatalogSha256;

        static SpecialScreenCatalog()
        {
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Ifce.SpecialScreen107");
            if (stream == null) throw new InvalidDataException("缺少专属screen效果契约");
            using JsonDocument document = JsonDocument.Parse(stream);
            JsonElement root = document.RootElement;
            if (root.GetProperty("schema").GetString() != "ifce.special-screen.1")
                throw new InvalidDataException("专属screen契约版本不支持");
            GameAssemblySha256 = root.GetProperty("gameAssemblySha256").GetString();
            AddressablesCatalogSha256 = Text(root, "addressablesCatalogSha256");
            foreach (JsonElement item in root.GetProperty("families").EnumerateArray())
            {
                var family = new Family { Name = Text(item, "prefix"), AssetKey = Text(item, "assetKey"), BackgroundPrefab = Text(item, "backgroundPrefab") };
                JsonElement materials = item.GetProperty("materials");
                family.Background = ReadMaterial(materials.GetProperty("background"));
                family.Post = ReadMaterial(materials.GetProperty("post"));
                var bundles = new List<Bundle>();
                foreach (JsonElement bundle in item.GetProperty("bundles").EnumerateArray())
                    bundles.Add(new Bundle { File = Text(bundle, "bundle"), Hash = Text(bundle, "bundleSha256") });
                family.Bundles = bundles.ToArray();
                Families.Add(family.Name, family);
            }
            foreach (JsonElement item in root.GetProperty("effects").EnumerateArray())
            {
                var parameters = new List<Parameter>(4);
                foreach (JsonElement parameter in item.GetProperty("parameters").EnumerateArray())
                {
                    JsonElement component = parameter.GetProperty("component");
                    parameters.Add(new Parameter {
                        Property = Text(parameter, "property"), Kind = Text(parameter, "kind"),
                        Component = component.ValueKind == JsonValueKind.Null ? -1 : component.GetInt32()
                    });
                    var p = parameters[parameters.Count - 1];
                    if (parameter.TryGetProperty("default", out var initial)) p.Default = initial.GetSingle();
                    if (parameter.TryGetProperty("min", out var min)) p.Min = min.GetSingle();
                    if (parameter.TryGetProperty("max", out var max)) p.Max = max.GetSingle();
                    if (parameter.TryGetProperty("discrete", out var discrete)) p.Discrete = discrete.GetBoolean();
                }
                var effect = new Effect {
                    Id = item.GetProperty("id").GetInt32(), Name = Text(item, "name"),
                    Family = Text(item, "family"), Channel = Text(item, "channel"),
                    Keyword = item.GetProperty("keyword").GetString(), Parameters = parameters.ToArray(),
                    ExclusiveKeywords = Strings(item.GetProperty("exclusiveWith")),
                    AlsoBackgroundProperties = Strings(item.GetProperty("alsoBackgroundProperties"))
                };
                if (effect.Id < 1000 || effect.Parameters.Length < 1 || effect.Parameters.Length > 4 ||
                    (!Families.ContainsKey(effect.Family) && effect.Family != "common")) throw new InvalidDataException("专属screen契约错误");
                Effects.Add(effect.Id, effect);
            }
        }

        internal static int CommonMain(int id) => id switch {
            >= 2000 and <= 2003 => 2000, >= 2004 and <= 2005 => 2004,
            >= 2006 and <= 2007 => 2006, >= 2008 and <= 2009 => 2008, _ => 0
        };

        internal static void Validate(Effect effect, int index, float value, double duration)
        {
            var p = effect.Parameters[index];
            if (!float.IsFinite(value) || value < p.Min || value > p.Max ||
                (p.Discrete && (value != MathF.Truncate(value) || duration != 0)))
                throw new InvalidOperationException("screen参数或离散过渡无效：" + effect.Name + "/" + p.Property);
        }

        private static string Text(JsonElement element, string name) => element.GetProperty(name).GetString();
        private static string[] Strings(JsonElement array)
        {
            var result = new List<string>();
            foreach (JsonElement item in array.EnumerateArray()) result.Add(item.GetString());
            return result.ToArray();
        }
        private static MaterialSource ReadMaterial(JsonElement element) => new MaterialSource {
            Member = Text(element, "member"), Shader = Text(element, "shader"),
            Keywords = Strings(element.GetProperty("keywords"))
        };
    }
}
