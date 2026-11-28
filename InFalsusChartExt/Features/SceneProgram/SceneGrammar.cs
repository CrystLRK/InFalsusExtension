using System;
using System.Collections.Generic;
using System.Text.Json;

namespace InFalsusChartExt
{
    /// <summary>Pure-data validation; never invokes a Unity/IL2CPP method.</summary>
    internal static class SceneGrammar
    {
        internal static readonly HashSet<string> Eases = new HashSet<string>(StringComparer.Ordinal)
            { "linear", "sinein", "sineout", "sineinout", "cubicin", "cubicout", "cubicinout" };
        private static readonly Dictionary<string, int> Arities = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["material/bind"] = 2, ["material/float"] = 5, ["material/vec4"] = 8,
            ["material/color"] = 8, ["material/keyword"] = 3, ["material/curve"] = 3, ["material/unbind"] = 2,
            ["video/play"] = 5, ["video/pause"] = 1, ["video/resume"] = 1, ["video/seek"] = 2, ["video/stop"] = 1,
            ["object/visible"] = 2, ["object/pose"] = 4, ["object/color"] = 7, ["camera/pose"] = 4,
            ["rule/enable"] = 1, ["rule/disable"] = 1, ["instance/prepare"] = 1,
            ["instance/clear"] = 2, ["instance/release"] = 1,
        };
        internal static readonly Dictionary<string, int> ScreenArities = new Dictionary<string, int>(StringComparer.Ordinal)
            { ["blur"] = 1, ["crt"] = 1, ["chromatic"] = 4, ["glass"] = 5, ["analogglitch"] = 5, ["clear"] = 0 };

        private static JsonElement Lookup(JsonElement table, string name)
        {
            SceneJson.Id(name);
            SceneJson.Require(table.TryGetProperty(name, out JsonElement found), "引用不存在 " + name);
            return found;
        }
        private static void OneOf(string value, params string[] options)
        { SceneJson.Require(Array.IndexOf(options, value) >= 0, "未支持的定义值 " + value); }
        private static string Arg(JsonElement args, int index) => SceneJson.Id(args[index].GetString());
        private static void Flag(JsonElement value)
        { int n = SceneJson.Integer(value, 0); SceneJson.Require(n <= 1, "开关须为0/1"); }

        internal static void ValidateAction(SceneAction action, JsonElement definitions)
        {
            JsonElement args = action.Args;
            SceneJson.Require(args.ValueKind == JsonValueKind.Array, "动作参数须为数组");
            string key = action.Domain + "/" + action.Operation;
            if (key == "screen/set")
            {
                SceneJson.Require(args.GetArrayLength() >= 3 &&
                    ScreenArities.TryGetValue(args[1].GetString(), out int count) && args.GetArrayLength() == count + 3,
                    "screen参数数目/效果未支持");
            }
            else SceneJson.Require(Arities.TryGetValue(key, out int count) && args.GetArrayLength() == count,
                "未知动作或参数数目不符 " + key);
            string name = Arg(args, 0);
            Lookup(definitions.GetProperty(action.Domain == "rule" ? "rules" : "instances"), name);
            string operation = action.Operation;
            if (action.Domain == "material")
            {
                Arg(args, 1);
                if (operation == "bind") Lookup(definitions.GetProperty("resources"), args[1].GetString());
                else if (operation == "keyword") Flag(args[2]);
                else if (operation == "curve") Lookup(definitions.GetProperty("curves"), Arg(args, 2));
            }
            if ((action.Domain == "material" && (operation == "float" || operation == "vec4" || operation == "color")) ||
                (action.Domain == "object" && operation == "color"))
            {
                int start = action.Domain == "object" ? 1 : 2;
                for (int i = start; i < args.GetArrayLength() - 1; i++) SceneJson.Number(args[i]);
                SceneJson.Number(args[args.GetArrayLength() - 2], 0);
                SceneJson.Require(Eases.Contains(args[args.GetArrayLength() - 1].GetString()), "未知ease");
                if (operation == "color") SceneJson.Require(SceneJson.Number(args[start + 3], 0) <= 1, "alpha须为0..1");
            }
            if (operation == "pose")
            {
                Lookup(definitions.GetProperty(action.Domain == "camera" ? "cameraPoses" : "poses"), Arg(args, 1));
                SceneJson.Number(args[2], 0);
                SceneJson.Require(Eases.Contains(args[3].GetString()), "未知pose ease");
            }
            if (key == "object/visible") Flag(args[1]);
            if (key == "instance/clear") SceneJson.Number(args[1], 0);
            if (key == "video/seek") SceneJson.Number(args[1], 0);
            if (key == "video/play")
            {
                JsonElement clip = Lookup(definitions.GetProperty("resources"), Arg(args, 1));
                SceneJson.Require(SceneJson.Text(clip, "kind") == "nativeVideo", "play需要视频资源");
                SceneJson.Number(args[2], 0);
                OneOf(args[3].GetString(), "once", "loop"); OneOf(args[4].GetString(), "muted", "embedded", "paired");
                if (args[4].GetString() == "paired")
                    Lookup(definitions.GetProperty("resources"), SceneJson.Text(clip, "pairedAudio"));
            }
            if (key == "screen/set")
                for (int i = 2; i < args.GetArrayLength(); i++) SceneJson.Number(args[i], i == args.GetArrayLength() - 1 ? 0 : double.NegativeInfinity);
        }

        internal static void ValidateDefinitions(JsonElement definitions)
        {
            JsonElement resources = definitions.GetProperty("resources");
            foreach (JsonProperty entry in resources.EnumerateObject())
            {
                JsonElement value = entry.Value;
                SceneJson.Fields(value, "kind lookup expectedIdentity pairedAudio description");
                string kind = SceneJson.Text(value, "kind");
                OneOf(kind, "nativeAsset", "nativePrefab", "nativeVideo", "materialMember");
                JsonElement lookup = value.GetProperty("lookup");
                if (kind == "materialMember")
                {
                    SceneJson.Fields(lookup, "container member");
                    Lookup(resources, SceneJson.Text(lookup, "container"));
                    SceneJson.Require(!string.IsNullOrEmpty(SceneJson.Text(lookup, "member")), "材质成员为空");
                }
                else
                {
                    string field = kind == "nativeVideo" ? "videoFileName" : "addressablesKey";
                    SceneJson.Fields(lookup, field);
                    SceneJson.Require(!string.IsNullOrEmpty(SceneJson.Text(lookup, field)), "资源键为空");
                }
                if (value.TryGetProperty("pairedAudio", out JsonElement paired)) Lookup(resources, paired.GetString());
                JsonElement identity = value.GetProperty("expectedIdentity");
                SceneJson.Require(identity.ValueKind == JsonValueKind.Object, "编译资源缺确切身份");
                foreach (JsonProperty field in identity.EnumerateObject())
                    if (field.Name.EndsWith("pathId", StringComparison.OrdinalIgnoreCase))
                        SceneJson.Require(field.Value.ValueKind == JsonValueKind.String &&
                            long.TryParse(field.Value.GetString(), out _), "PathID须为64位十进制字符串");
            }
            var colors = new Dictionary<string, byte>(StringComparer.Ordinal);
            var stack = new Stack<(string Id, bool Exit)>();
            foreach (JsonProperty entry in resources.EnumerateObject())
            {
                stack.Push((entry.Name, false));
                while (stack.Count > 0)
                {
                    var item = stack.Pop();
                    if (item.Exit) { colors[item.Id] = 2; continue; }
                    colors.TryGetValue(item.Id, out byte color);
                    SceneJson.Require(color != 1, "资源引用环");
                    if (color == 2) continue;
                    colors[item.Id] = 1; stack.Push((item.Id, true));
                    JsonElement r = resources.GetProperty(item.Id);
                    if (r.TryGetProperty("pairedAudio", out JsonElement p)) stack.Push((p.GetString(), false));
                    if (r.GetProperty("lookup").TryGetProperty("container", out JsonElement c)) stack.Push((c.GetString(), false));
                }
            }

            foreach (JsonProperty entry in definitions.GetProperty("instances").EnumerateObject())
            {
                JsonElement instance = entry.Value;
                SceneJson.Fields(instance, "kind resource rendererBackend initial order renderContract description");
                string kind = SceneJson.Text(instance, "kind");
                OneOf(kind, "background", "object", "material", "video", "screen", "camera");
                OneOf(SceneJson.Text(instance, "rendererBackend"), "PrefabRenderer", "GraphPass");
                if (instance.TryGetProperty("resource", out JsonElement resource)) Lookup(resources, resource.GetString());
                else SceneJson.Require(kind == "screen" || kind == "camera", "实例缺少资源");
                SceneJson.Integer(instance.GetProperty("order"));
                JsonElement initial = instance.GetProperty("initial");
                SceneJson.Fields(initial, "material visible playing pose properties keywords");
                if (initial.TryGetProperty("material", out JsonElement material)) Lookup(resources, material.GetString());
                foreach (string flag in new[] { "visible", "playing" })
                    if (initial.TryGetProperty(flag, out JsonElement v))
                        SceneJson.Require(v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.False, "初始开关须为bool");
            }
            foreach (string table in new[] { "poses", "cameraPoses" })
                foreach (JsonProperty entry in definitions.GetProperty(table).EnumerateObject())
                {
                    JsonElement pose = entry.Value;
                    SceneJson.Fields(pose, "position quaternion scale space positionUnit projection fov orthographicSize");
                    foreach (var field in new[] { ("position", 3), ("quaternion", 4), ("scale", 3) })
                    {
                        JsonElement vector = pose.GetProperty(field.Item1);
                        SceneJson.Require(vector.ValueKind == JsonValueKind.Array && vector.GetArrayLength() == field.Item2, "姿态需要完整分量");
                        foreach (JsonElement number in vector.EnumerateArray()) SceneJson.Number(number);
                    }
                    JsonElement q = pose.GetProperty("quaternion");
                    SceneJson.Require(q[0].GetDouble() != 0 || q[1].GetDouble() != 0 || q[2].GetDouble() != 0 || q[3].GetDouble() != 0, "四元数不可全零");
                    OneOf(SceneJson.Text(pose, "space"), "local", "scene");
                    if (table == "cameraPoses")
                    {
                        OneOf(SceneJson.Text(pose, "projection"), "perspective", "orthographic");
                        SceneJson.Number(pose.GetProperty("fov"), 0); SceneJson.Number(pose.GetProperty("orthographicSize"), 0);
                    }
                }
            JsonElement signals = definitions.GetProperty("signals");
            foreach (JsonProperty entry in signals.EnumerateObject())
            {
                JsonElement signal = entry.Value;
                SceneJson.Fields(signal, "source valueType unit scope fields contract required description");
                SceneGraph.ParseType(SceneJson.Text(signal, "valueType"));
                string source = SceneJson.Text(signal, "source"), type = SceneJson.Text(signal, "valueType");
                if (source == "chart.timeMs") SceneJson.Require(type == "float64", "谱面时钟须为float64");
                else if (source == "engine.frameCount") SceneJson.Require(type == "int32", "帧计数须为int32");
                else if (source == "session.recordFinalized") SceneJson.Require(type == "recordEvent", "记录须为真实事件");
                else SceneJson.Require(source == "source-specific" && signal.TryGetProperty("contract", out _), "缺已验证只读信号契约");
            }
            foreach (JsonProperty entry in definitions.GetProperty("curves").EnumerateObject())
            {
                JsonElement curve = entry.Value;
                SceneJson.Fields(curve, "kind valueType unit keys ease before after periodMs nodes output clock durationMs");
                string kind = SceneJson.Text(curve, "kind"), type = SceneJson.Text(curve, "valueType");
                SceneValueKind valueKind = SceneGraph.ParseType(type);
                SceneJson.Require(valueKind != SceneValueKind.Bool && valueKind != SceneValueKind.RecordEvent, "曲线类型无效");
                string before = SceneJson.Text(curve, "before"), after = SceneJson.Text(curve, "after");
                OneOf(before, "hold", "zero", "loop"); OneOf(after, "hold", "zero", "loop");
                if (before == "loop" || after == "loop") SceneJson.Require(SceneJson.Number(curve.GetProperty("periodMs"), 0) > 0, "循环周期须正");
                if (kind == "expression") SceneGraph.Compile(curve, signals, true);
                else
                {
                    SceneJson.Require(kind == "keyframes" && Eases.Contains(SceneJson.Text(curve, "ease")), "曲线/ease未支持");
                    JsonElement keys = curve.GetProperty("keys");
                    SceneJson.Require(keys.ValueKind == JsonValueKind.Array && keys.GetArrayLength() > 0 && keys.GetArrayLength() <= 65536, "关键帧缺失/超限");
                    double last = -1;
                    foreach (JsonElement key in keys.EnumerateArray())
                    {
                        SceneJson.Fields(key, "timeMs value"); double time = SceneJson.Number(key.GetProperty("timeMs"), 0);
                        SceneJson.Require(time > last, "关键帧时刻须递增"); last = time;
                        SceneValue.FromJson(key.GetProperty("value"), valueKind);
                    }
                }
            }
            var ruleOrders = new HashSet<int>();
            foreach (JsonProperty entry in definitions.GetProperty("rules").EnumerateObject())
            {
                JsonElement rule = entry.Value;
                SceneJson.Fields(rule, "trigger signal condition priority actions description sourceOrder");
                SceneJson.Require(ruleOrders.Add(SceneJson.Integer(rule.GetProperty("sourceOrder"), 0)), "规则声明顺序重复");
                string trigger = SceneJson.Text(rule, "trigger");
                OneOf(trigger, "rise", "fall", "change", "onceWhenTrue", "perEvent");
                SceneJson.Require(SceneGraph.Compile(rule.GetProperty("condition"), signals).Kind == SceneValueKind.Bool, "规则条件须为bool");
                SceneJson.Integer(rule.GetProperty("priority"));
                if (trigger == "perEvent") SceneJson.Require(SceneJson.Text(Lookup(signals, SceneJson.Text(rule, "signal")), "valueType") == "recordEvent", "perEvent需要真实事件信号");
                JsonElement actions = rule.GetProperty("actions");
                SceneJson.Require(actions.ValueKind == JsonValueKind.Array && actions.GetArrayLength() <= 1000000, "规则动作超限");
                int index = 0;
                foreach (JsonElement template in actions.EnumerateArray())
                {
                    SceneJson.Fields(template, "delayMs domain operation args");
                    string domain = SceneJson.Text(template, "domain");
                    SceneJson.Require(domain != "rule", "规则不得递归修改规则");
                    ValidateAction(new SceneAction(++index, SceneJson.Number(template.GetProperty("delayMs"), 0), index,
                        domain, SceneJson.Text(template, "operation"), template.GetProperty("args")), definitions);
                }
            }
            for (int i = 0; i < ruleOrders.Count; i++) SceneJson.Require(ruleOrders.Contains(i), "规则声明顺序须连续");
        }
    }
}
