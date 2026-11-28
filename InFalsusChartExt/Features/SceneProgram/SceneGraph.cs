using System;
using System.Collections.Generic;
using System.Text.Json;

namespace InFalsusChartExt
{
    internal enum SceneValueKind { Float32, Float64, Int32, Bool, Vec4, Color, RecordEvent }

    internal readonly struct SceneValue
    {
        internal readonly SceneValueKind Kind;
        internal readonly double X, Y, Z, W;
        internal bool Bool => Kind == SceneValueKind.Bool && X != 0;
        private SceneValue(SceneValueKind kind, double x, double y, double z, double w)
        { Kind = kind; X = x; Y = y; Z = z; W = w; }
        private static double Round(double value, SceneValueKind kind)
        {
            if (kind == SceneValueKind.Float32 || kind == SceneValueKind.Vec4 || kind == SceneValueKind.Color) value = (float)value;
            SceneJson.Require(double.IsFinite(value), "非有限表达式结果");
            if (kind == SceneValueKind.Int32) SceneJson.Require(value == Math.Truncate(value) && value >= int.MinValue && value <= int.MaxValue, "int32结果越界/非整数");
            return value;
        }
        internal static SceneValue Number(double value, SceneValueKind kind = SceneValueKind.Float64)
        { SceneJson.Require(kind == SceneValueKind.Float32 || kind == SceneValueKind.Float64 || kind == SceneValueKind.Int32, "需要数值类型"); return new SceneValue(kind, Round(value, kind), 0, 0, 0); }
        internal static SceneValue Boolean(bool value) => new SceneValue(SceneValueKind.Bool, value ? 1 : 0, 0, 0, 0);
        internal static SceneValue Vector(double x, double y, double z, double w, SceneValueKind kind = SceneValueKind.Vec4) =>
            new SceneValue(kind, Round(x, kind), Round(y, kind), Round(z, kind), Round(w, kind));
        internal static SceneValue FromJson(JsonElement value, SceneValueKind kind)
        {
            if (kind == SceneValueKind.Bool)
            {
                SceneJson.Require(value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False, "需要bool值");
                return Boolean(value.GetBoolean());
            }
            if (kind == SceneValueKind.Vec4 || kind == SceneValueKind.Color)
            {
                SceneJson.Require(value.ValueKind == JsonValueKind.Array && value.GetArrayLength() == 4, "需要四分量");
                return Vector(SceneJson.Number(value[0]), SceneJson.Number(value[1]), SceneJson.Number(value[2]), SceneJson.Number(value[3]), kind);
            }
            SceneJson.Require(kind != SceneValueKind.RecordEvent, "不得创建伪造记录事件");
            return Number(SceneJson.Number(value), kind);
        }
    }

    internal interface ISceneSignalSnapshot
    {
        bool TryRead(string signalId, string field, out SceneValue value);
    }

    /// <summary>Immutable instructions. Each session owns its separate value buffer.</summary>
    internal sealed class SceneGraph
    {
        private sealed class Node
        {
            internal string Op, Kernel, Signal, Field, Parameter;
            internal SceneValueKind Kind;
            internal SceneValue Constant;
            internal int[] Inputs;
        }
        private readonly Node[] _nodes;
        private readonly int _output;
        internal readonly SceneValueKind Kind;
        internal int ValueCount => _nodes.Length;
        private SceneGraph(Node[] nodes, int output, SceneValueKind kind) { _nodes = nodes; _output = output; Kind = kind; }

        internal static SceneValueKind ParseType(string type) => type switch
        {
            "float32" => SceneValueKind.Float32, "float64" => SceneValueKind.Float64, "int32" => SceneValueKind.Int32,
            "bool" => SceneValueKind.Bool, "vec4" => SceneValueKind.Vec4, "color" => SceneValueKind.Color,
            "recordEvent" => SceneValueKind.RecordEvent, _ => throw SceneJson.Error("未知表达式类型 " + type),
        };
        private static bool Scalar(SceneValueKind kind) => kind == SceneValueKind.Float32 || kind == SceneValueKind.Float64 || kind == SceneValueKind.Int32;
        private static bool Floating(SceneValueKind kind) => kind == SceneValueKind.Float32 || kind == SceneValueKind.Float64;

        internal static SceneGraph Compile(JsonElement graph, JsonElement signals, bool curve = false)
        {
            SceneJson.Fields(graph, curve ? "kind valueType unit keys ease before after periodMs nodes output clock durationMs" : "valueType unit nodes output");
            SceneValueKind kind = ParseType(SceneJson.Text(graph, "valueType"));
            SceneJson.Require(kind != SceneValueKind.RecordEvent && !string.IsNullOrEmpty(SceneJson.Text(graph, "unit")), "图缺单位/输出类型无效");
            JsonElement raw = graph.GetProperty("nodes");
            SceneJson.Require(raw.ValueKind == JsonValueKind.Array && raw.GetArrayLength() > 0 && raw.GetArrayLength() <= 65536, "图节点缺失/超限");
            var positions = new Dictionary<string, int>(StringComparer.Ordinal);
            var nodes = new List<Node>(raw.GetArrayLength());
            foreach (JsonElement item in raw.EnumerateArray())
            {
                SceneJson.Fields(item, "id op valueType unit value signalId field inputs params kernel");
                string id = SceneJson.Id(SceneJson.Text(item, "id"));
                SceneJson.Require(!positions.ContainsKey(id), "图节点重复");
                var node = new Node { Op = SceneJson.Text(item, "op"), Kind = ParseType(SceneJson.Text(item, "valueType")) };
                var inputs = new List<int>();
                if (item.TryGetProperty("inputs", out JsonElement refs))
                {
                    SceneJson.Require(refs.ValueKind == JsonValueKind.Array, "节点inputs须为数组");
                    foreach (JsonElement reference in refs.EnumerateArray())
                    {
                        SceneJson.Require(positions.TryGetValue(reference.GetString(), out int position), "图存在环/未定义节点");
                        inputs.Add(position);
                    }
                }
                node.Inputs = inputs.ToArray();
                void Count(int expected) => SceneJson.Require(inputs.Count == expected, "图操作输入数目不符 " + node.Op);
                SceneValueKind Input(int index) => nodes[inputs[index]].Kind;
                if (node.Op == "const") { Count(0); node.Constant = SceneValue.FromJson(item.GetProperty("value"), node.Kind); }
                else if (node.Op == "signal")
                {
                    Count(0); node.Signal = SceneJson.Id(SceneJson.Text(item, "signalId"));
                    SceneJson.Require(signals.TryGetProperty(node.Signal, out JsonElement declaration), "未声明信号");
                    if (item.TryGetProperty("field", out JsonElement field))
                    {
                        node.Field = SceneJson.Id(field.GetString());
                        SceneJson.Require(declaration.GetProperty("fields").TryGetProperty(node.Field, out JsonElement fieldType) && ParseType(fieldType.GetString()) == node.Kind, "事件字段类型未声明");
                    }
                    else SceneJson.Require(ParseType(SceneJson.Text(declaration, "valueType")) == node.Kind && node.Kind != SceneValueKind.RecordEvent, "信号类型不符/不能把记录当标量");
                }
                else if (node.Op == "kernel")
                {
                    node.Kernel = SceneJson.Id(SceneJson.Text(item, "kernel"));
                    if (item.TryGetProperty("params", out JsonElement parameters)) SceneJson.Fields(parameters, "");
                    switch (node.Kernel)
                    {
                        case "cast.float32": case "cast.float64":
                            Count(1); SceneJson.Require(Scalar(Input(0)) && node.Kind == (node.Kernel == "cast.float32" ? SceneValueKind.Float32 : SceneValueKind.Float64), "显式精度转换类型不符"); break;
                        case "native107.r2": Count(1); SceneJson.Require(Input(0) == SceneValueKind.Int32 && node.Kind == SceneValueKind.Vec4, "R2需要真实int32帧数"); break;
                        case "native107.smoothstep": Count(1); SceneJson.Require(Input(0) == SceneValueKind.Float32 && node.Kind == SceneValueKind.Float32, "smoothstep需要float32"); break;
                        case "compose.vec4": Count(4); SceneJson.Require(node.Kind == SceneValueKind.Vec4 && inputs.TrueForAll(i => nodes[i].Kind == SceneValueKind.Float32), "组装vec4类型不符"); break;
                        default: throw SceneJson.Error("未支持纯数学核 " + node.Kernel);
                    }
                }
                else
                {
                    int count = node.Op switch { "sum" or "product" or "subtract" or "divide" or "compare" or "and" or "or" => 2,
                        "select" or "clamp" or "lerp" => 3, "sin" or "cos" or "floor" or "ceil" or "frac" or "negate" or "not" or "ease" => 1,
                        _ => throw SceneJson.Error("未知图操作 " + node.Op) };
                    Count(count);
                    if (node.Op == "compare")
                    {
                        SceneJson.Fields(item.GetProperty("params"), "operator");
                        node.Parameter = SceneJson.Text(item.GetProperty("params"), "operator");
                        SceneJson.Require(node.Kind == SceneValueKind.Bool && Input(0) == Input(1) &&
                            (Scalar(Input(0)) || Input(0) == SceneValueKind.Bool) &&
                            Array.IndexOf(new[] { "eq", "ne", "lt", "le", "gt", "ge" }, node.Parameter) >= 0,
                            "比较类型/操作不符");
                        if (Input(0) == SceneValueKind.Bool) SceneJson.Require(node.Parameter == "eq" || node.Parameter == "ne", "bool仅允许相等比较");
                    }
                    else if (node.Op == "not" || node.Op == "and" || node.Op == "or")
                        SceneJson.Require(node.Kind == SceneValueKind.Bool && inputs.TrueForAll(i => nodes[i].Kind == SceneValueKind.Bool), "逻辑类型不符");
                    else if (node.Op == "select")
                        SceneJson.Require(Input(0) == SceneValueKind.Bool && Input(1) == node.Kind && Input(2) == node.Kind, "select类型不符");
                    else
                    {
                        SceneJson.Require(Scalar(node.Kind) || node.Kind == SceneValueKind.Vec4 || node.Kind == SceneValueKind.Color, "数学输出类型不符");
                        if (node.Op == "lerp") SceneJson.Require(Input(0) == node.Kind && Input(1) == node.Kind && Floating(Input(2)), "lerp类型不符");
                        else SceneJson.Require(inputs.TrueForAll(i => nodes[i].Kind == node.Kind), "数学输入须同类型或显式转换");
                        if (node.Op == "sin" || node.Op == "cos" || node.Op == "floor" || node.Op == "ceil" || node.Op == "frac" || node.Op == "ease")
                            SceneJson.Require(Floating(node.Kind), "数学函数需要浮点标量");
                        if (node.Op == "ease")
                        {
                            SceneJson.Fields(item.GetProperty("params"), "ease"); node.Parameter = SceneJson.Text(item.GetProperty("params"), "ease");
                            SceneJson.Require(SceneGrammar.Eases.Contains(node.Parameter), "未知ease");
                        }
                    }
                }
                positions.Add(id, nodes.Count); nodes.Add(node);
            }
            SceneJson.Require(positions.TryGetValue(SceneJson.Text(graph, "output"), out int output) && nodes[output].Kind == kind, "图输出缺失/类型不符");
            return new SceneGraph(nodes.ToArray(), output, kind);
        }

        internal SceneValue Evaluate(ISceneSignalSnapshot signals, SceneValue[] buffer)
        {
            SceneJson.Require(buffer.Length == _nodes.Length, "图值缓冲不匹配");
            for (int i = 0; i < _nodes.Length; i++)
            {
                Node n = _nodes[i];
                SceneValue a = n.Inputs.Length > 0 ? buffer[n.Inputs[0]] : default;
                SceneValue b = n.Inputs.Length > 1 ? buffer[n.Inputs[1]] : default;
                SceneValue c = n.Inputs.Length > 2 ? buffer[n.Inputs[2]] : default;
                SceneValue result;
                switch (n.Op)
                {
                    case "const": result = n.Constant; break;
                    case "signal":
                        if (!signals.TryRead(n.Signal, n.Field, out result) || result.Kind != n.Kind)
                            throw SceneJson.Error("信号不可用/类型不符 " + n.Signal);
                        break;
                    case "kernel":
                        if (n.Kernel == "native107.r2") result = R2((int)a.X);
                        else if (n.Kernel == "native107.smoothstep")
                        { float u = (float)a.X, twice = u + u, square = u * u; result = SceneValue.Number((3f - twice) * square, n.Kind); }
                        else if (n.Kernel == "compose.vec4") result = SceneValue.Vector(a.X, b.X, c.X, buffer[n.Inputs[3]].X);
                        else result = SceneValue.Number(a.X, n.Kind);
                        break;
                    case "select": result = a.Bool ? b : c; break;
                    case "not": result = SceneValue.Boolean(!a.Bool); break;
                    case "and": result = SceneValue.Boolean(a.Bool && b.Bool); break;
                    case "or": result = SceneValue.Boolean(a.Bool || b.Bool); break;
                    case "compare": result = SceneValue.Boolean(n.Parameter switch { "eq" => a.X == b.X, "ne" => a.X != b.X,
                        "lt" => a.X < b.X, "le" => a.X <= b.X, "gt" => a.X > b.X, "ge" => a.X >= b.X, _ => false }); break;
                    default:
                        if (n.Kind == SceneValueKind.Vec4 || n.Kind == SceneValueKind.Color)
                            result = SceneValue.Vector(Calculate(n, a.X, b.X, c.X), Calculate(n, a.Y, b.Y, n.Op == "lerp" ? c.X : c.Y),
                                Calculate(n, a.Z, b.Z, n.Op == "lerp" ? c.X : c.Z), Calculate(n, a.W, b.W, n.Op == "lerp" ? c.X : c.W), n.Kind);
                        else result = SceneValue.Number(Calculate(n, a.X, b.X, c.X), n.Kind);
                        break;
                }
                buffer[i] = result;
            }
            return buffer[_output];
        }

        internal static SceneValue R2(int frame)
        {
            double x = (double)frame * 0.7548776662466927, y = (double)frame * 0.5698402909980532;
            return SceneValue.Vector((float)(x - Math.Floor(x)), (float)(y - Math.Floor(y)), 0, 0);
        }
        private static double Calculate(Node n, double a, double b, double c)
        {
            bool f = n.Kind == SceneValueKind.Float32 || n.Kind == SceneValueKind.Vec4 || n.Kind == SceneValueKind.Color;
            switch (n.Op)
            {
                case "sum": return f ? (float)a + (float)b : a + b;
                case "subtract": return f ? (float)a - (float)b : a - b;
                case "product": return f ? (float)a * (float)b : a * b;
                case "divide": SceneJson.Require(b != 0, "表达式除零"); return f ? (float)a / (float)b : a / b;
                case "clamp": SceneJson.Require(b <= c, "clamp边界倒置"); return Math.Min(c, Math.Max(b, a));
                case "lerp": if (f) { float delta = (float)b - (float)a, product = delta * (float)c; return product + (float)a; } return a + (b - a) * c;
                case "sin": return f ? MathF.Sin((float)a) : Math.Sin(a);
                case "cos": return f ? MathF.Cos((float)a) : Math.Cos(a);
                case "floor": return Math.Floor(a);
                case "ceil": return Math.Ceiling(a);
                case "frac": return f ? (float)a - MathF.Floor((float)a) : a - Math.Floor(a);
                case "negate": return -a;
                case "ease": return Ease(n.Parameter, a);
                default: throw SceneJson.Error("未支持数学操作 " + n.Op);
            }
        }
        internal static double Ease(string name, double value)
        {
            double u = Math.Min(1, Math.Max(0, value));
            return name switch
            {
                "linear" => u, "sinein" => 1 - Math.Cos(u * Math.PI / 2), "sineout" => Math.Sin(u * Math.PI / 2),
                "sineinout" => (1 - Math.Cos(Math.PI * u)) / 2, "cubicin" => u * u * u,
                "cubicout" => 1 - Math.Pow(1 - u, 3), "cubicinout" => u < .5 ? 4 * u * u * u : 1 - Math.Pow(2 - 2 * u, 3) / 2,
                _ => throw SceneJson.Error("未知ease"),
            };
        }
    }
}
