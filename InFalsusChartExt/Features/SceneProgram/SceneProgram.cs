using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace InFalsusChartExt
{
    /// <summary>Immutable, payload-bound data. No Unity object or session state.</summary>
    internal sealed class SceneProgram
    {
        internal const uint MarkerFlags = (0x53434Eu << 8) | 4u;
        internal const int MaxBytes = 64 * 1024 * 1024;
        internal static readonly string[] Tables =
            { "resources", "instances", "poses", "cameraPoses", "curves", "signals", "rules" };

        internal readonly string ProgramHash;
        internal readonly string PayloadHash;
        internal readonly string LogicalChartKey;
        internal readonly string SourcePath;
        internal readonly string ParserKey;
        internal readonly JsonElement Target;
        internal readonly JsonElement Definitions;
        internal readonly IReadOnlyList<SceneAction> Actions;

        private SceneProgram(JsonElement root, string logicalKey, string sourcePath, string parserKey,
                             string payloadHash, SceneAction[] actions)
        {
            ProgramHash = root.GetProperty("programSha256").GetString();
            PayloadHash = payloadHash;
            LogicalChartKey = logicalKey;
            SourcePath = Path.GetFullPath(sourcePath);
            ParserKey = parserKey;
            Target = root.GetProperty("target").Clone();
            Definitions = root.GetProperty("definitions").Clone();
            Actions = Array.AsReadOnly(actions);
        }

        internal static bool IsMarker(Icp1Codec.Note note) =>
            note != null && note.Type == 3 && note.Flags == MarkerFlags;

        internal static SceneProgram Load(byte[] payload, Icp1Codec.Chart chart, string sourcePath,
                                          string logicalKey, string parserKey, string gameHash)
        {
            var markers = chart.Notes.Where(IsMarker).ToArray();
            if (markers.Length == 0) return null;
            string sidecar = Path.Combine(Path.GetDirectoryName(sourcePath),
                Path.GetFileNameWithoutExtension(sourcePath) + ".scene.json");
            if (new FileInfo(sidecar).Length > MaxBytes)
                throw SceneJson.Error("scene清单超过64MiB");
            byte[] data = File.ReadAllBytes(sidecar);
            if (data.Length > MaxBytes) throw SceneJson.Error("scene清单超过64MiB");
            if (data.Length >= 3 && data[0] == 0xef && data[1] == 0xbb && data[2] == 0xbf)
                data = data.AsSpan(3).ToArray();
            using JsonDocument document = JsonDocument.Parse(data, new JsonDocumentOptions { MaxDepth = 64 });
            JsonElement root = document.RootElement;
            SceneJson.ValidateTree(root);
            SceneJson.Fields(root, "schemaVersion kind compilerVersion buildId target bindings definitions compiledActions programSha256 source diagnostics");
            SceneJson.Require(root.GetProperty("schemaVersion").GetInt32() == 1 &&
                SceneJson.Text(root, "kind") == "compiled" && SceneJson.Text(root, "compilerVersion") == "scene-2",
                "不支持的scene版本");
            string hash = SceneJson.Text(root, "programSha256");
            SceneJson.Require(SceneJson.Hash(root, "programSha256", "source", "diagnostics") == hash, "程序指纹不符");
            string payloadHash = SceneJson.HashBytes(payload);
            JsonElement bindings = root.GetProperty("bindings");
            SceneJson.Fields(bindings, "finalParserKey chartPayloadSha256 definitionsSha256");
            SceneJson.Require(SceneJson.Text(bindings, "finalParserKey") == parserKey &&
                SceneJson.Text(bindings, "chartPayloadSha256") == payloadHash, "SPC文件名/种子或载荷不匹配");
            JsonElement definitions = root.GetProperty("definitions");
            SceneJson.Fields(definitions, string.Join(" ", Tables));
            SceneJson.Require(SceneJson.Hash(definitions) == SceneJson.Text(bindings, "definitionsSha256"), "定义指纹不符");
            JsonElement target = root.GetProperty("target");
            SceneJson.Fields(target, "gameAssemblySha256 catalogVersion requiredCapabilities");
            SceneJson.Require(string.Equals(SceneJson.Text(target, "gameAssemblySha256"), gameHash,
                StringComparison.OrdinalIgnoreCase), "当前游戏DLL与scene目标不匹配");
            SceneJson.Id(SceneJson.Text(target, "catalogVersion"));
            foreach (string table in Tables)
            {
                JsonElement entries = definitions.GetProperty(table);
                SceneJson.Require(entries.ValueKind == JsonValueKind.Object, "定义表须为对象：" + table);
                int count = 0;
                foreach (JsonProperty entry in entries.EnumerateObject())
                {
                    SceneJson.Id(entry.Name);
                    SceneJson.Require(++count <= 65536 && entry.Value.ValueKind == JsonValueKind.Object, "定义数量/类型不符");
                }
            }
            SceneGrammar.ValidateDefinitions(definitions);
            JsonElement rawActions = root.GetProperty("compiledActions");
            SceneJson.Require(rawActions.ValueKind == JsonValueKind.Array && rawActions.GetArrayLength() > 0 &&
                rawActions.GetArrayLength() <= 1000000, "动作列表缺失/超限");
            var byId = new Dictionary<int, SceneAction>();
            var orders = new HashSet<int>();
            foreach (JsonElement raw in rawActions.EnumerateArray())
            {
                SceneJson.Fields(raw, "id timeMs markerTimeMs sourceOrder domain operation args");
                int id = SceneJson.Integer(raw.GetProperty("id"), 1);
                int order = SceneJson.Integer(raw.GetProperty("sourceOrder"), 0);
                double time = SceneJson.Number(raw.GetProperty("timeMs"), 0);
                uint hint = SceneJson.MarkerTime(time);
                SceneJson.Require(raw.GetProperty("markerTimeMs").GetUInt32() == hint, "动作精确时间与marker提示不符");
                var action = new SceneAction(id, time, order, SceneJson.Text(raw, "domain"),
                    SceneJson.Text(raw, "operation"), raw.GetProperty("args").Clone());
                SceneGrammar.ValidateAction(action, definitions);
                SceneJson.Require(!byId.ContainsKey(id) && orders.Add(order), "动作ID/顺序重复");
                byId.Add(id, action);
            }
            var seen = new HashSet<int>();
            foreach (Icp1Codec.Note marker in markers)
            {
                SceneJson.Require(marker.Group >= 1 && marker.Group <= int.MaxValue &&
                    marker.Side == 4 && marker.EndMs == 0, "mode4 marker携带非法字段");
                int id = (int)marker.Group;
                SceneJson.Require(seen.Add(id) && byId.TryGetValue(id, out SceneAction action), "marker重复/无动作");
                SceneJson.Require(marker.StartMs == SceneJson.MarkerTime(byId[id].TimeMs), "marker时刻与精确动作不符");
                for (int i = 0; i < 4; i++)
                    SceneJson.Require(marker.Pairs[2 * i] == 0 && marker.Pairs[2 * i + 1] == 1 && marker.Cipher[i] == 1,
                        "mode4 marker包含隐藏参数");
            }
            SceneJson.Require(seen.Count == byId.Count, "动作缺少marker");
            SceneAction[] actions = byId.Values.OrderBy(a => a.TimeMs).ThenBy(a => a.SourceOrder).ToArray();
            return new SceneProgram(root, logicalKey, sourcePath, parserKey, payloadHash, actions);
        }
    }

    internal sealed class SceneAction
    {
        internal readonly int Id;
        internal readonly double TimeMs;
        internal readonly int SourceOrder;
        internal readonly string Domain;
        internal readonly string Operation;
        internal readonly JsonElement Args;
        private readonly string[] _strings;
        private readonly double[] _numbers;
        internal SceneAction(int id, double time, int order, string domain, string operation, JsonElement args)
        {
            Id = id; TimeMs = time; SourceOrder = order; Domain = domain; Operation = operation; Args = args;
            _strings = new string[args.GetArrayLength()]; _numbers = new double[args.GetArrayLength()];
            for (int i = 0; i < _strings.Length; i++)
            {
                if (args[i].ValueKind == JsonValueKind.String) _strings[i] = args[i].GetString();
                else _numbers[i] = SceneJson.Number(args[i]);
            }
        }
        internal string Text(int index) => _strings[index] ?? throw SceneJson.Error("动作参数不是字符串");
        internal double Number(int index) => _strings[index] == null ? _numbers[index] : throw SceneJson.Error("动作参数不是数值");
    }

    internal static class SceneJson
    {
        private static readonly Regex Identifier = new Regex("^[A-Za-z_][A-Za-z0-9_.-]*$", RegexOptions.CultureInvariant);
        internal static InvalidDataException Error(string message) => new InvalidDataException("scene：" + message);
        internal static void Require(bool condition, string message) { if (!condition) throw Error(message); }
        internal static string Text(JsonElement obj, string name) => obj.GetProperty(name).GetString() ?? throw Error("缺字符串 " + name);
        internal static string Id(string id) { Require(id != null && Identifier.IsMatch(id), "非法标识符"); return id; }
        internal static double Number(JsonElement element, double minimum = double.NegativeInfinity)
        {
            Require(element.ValueKind == JsonValueKind.Number && element.TryGetDouble(out _), "需要有限数值");
            double value = element.GetDouble();
            Require(double.IsFinite(value) && value >= minimum, "数值越界/非有限");
            return value;
        }
        internal static int Integer(JsonElement element, int minimum = int.MinValue)
        {
            double value = Number(element, minimum);
            Require(value <= int.MaxValue && value == Math.Truncate(value), "需要int32整数");
            return (int)value;
        }
        internal static uint MarkerTime(double value)
        {
            double result = Math.Floor(value + 0.5);
            Require(double.IsFinite(result) && result >= 0 && result <= uint.MaxValue, "marker时间超出uint32");
            return (uint)result;
        }
        internal static void Fields(JsonElement element, string allowed)
        {
            Require(element.ValueKind == JsonValueKind.Object, "需要对象");
            var names = new HashSet<string>(allowed.Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
            foreach (JsonProperty field in element.EnumerateObject())
                Require(names.Contains(field.Name), "未知字段 " + field.Name);
        }
        internal static void ValidateTree(JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Object)
            {
                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (JsonProperty child in value.EnumerateObject())
                {
                    Require(names.Add(child.Name), "重复JSON键 " + child.Name);
                    ValidateTree(child.Value);
                }
            }
            else if (value.ValueKind == JsonValueKind.Array)
            { foreach (JsonElement item in value.EnumerateArray()) ValidateTree(item); }
            else if (value.ValueKind == JsonValueKind.Number) Number(value);
        }
        internal static string HashBytes(byte[] data)
        { using SHA256 digest = SHA256.Create(); return Convert.ToHexString(digest.ComputeHash(data)); }
        internal static string Hash(JsonElement value, params string[] excludeRoot)
        {
            var builder = new StringBuilder();
            Canonical(value, builder, new HashSet<string>(excludeRoot, StringComparer.Ordinal));
            return HashBytes(new UTF8Encoding(false, true).GetBytes(builder.ToString()));
        }
        private static int CompareCodepoints(string a, string b)
        {
            int i = 0, j = 0;
            while (i < a.Length && j < b.Length)
            {
                int x = char.ConvertToUtf32(a, i), y = char.ConvertToUtf32(b, j);
                if (x != y) return x.CompareTo(y);
                i += x > 0xffff ? 2 : 1; j += y > 0xffff ? 2 : 1;
            }
            return (a.Length - i).CompareTo(b.Length - j);
        }
        private static void Quote(string text, StringBuilder b)
        {
            b.Append('"');
            foreach (char c in text)
            {
                switch (c)
                {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\b': b.Append("\\b"); break;
                    case '\f': b.Append("\\f"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    default: if (c < 32) b.Append("\\u" + ((int)c).ToString("x4")); else b.Append(c); break;
                }
            }
            b.Append('"');
        }
        private static void Canonical(JsonElement value, StringBuilder b, HashSet<string> exclude = null)
        {
            switch (value.ValueKind)
            {
                case JsonValueKind.Object:
                    b.Append('{'); bool first = true;
                    foreach (JsonProperty p in value.EnumerateObject().OrderBy(p => p.Name, Comparer<string>.Create(CompareCodepoints)))
                    {
                        if (exclude?.Contains(p.Name) == true) continue;
                        if (!first) b.Append(','); first = false; Quote(p.Name, b); b.Append(':'); Canonical(p.Value, b);
                    }
                    b.Append('}'); break;
                case JsonValueKind.Array:
                    b.Append('['); bool start = true;
                    foreach (JsonElement item in value.EnumerateArray())
                    { if (!start) b.Append(','); start = false; Canonical(item, b); }
                    b.Append(']'); break;
                case JsonValueKind.String: Quote(value.GetString(), b); break;
                case JsonValueKind.Number: b.Append(value.GetRawText()); break;
                case JsonValueKind.True: b.Append("true"); break;
                case JsonValueKind.False: b.Append("false"); break;
                case JsonValueKind.Null: b.Append("null"); break;
                default: throw Error("不支持的JSON值");
            }
        }
    }
}
