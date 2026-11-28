using System;
using System.Text.Json;

namespace InFalsusChartExt
{
    /// <summary>Immutable curve; local key time is relative to its bind action.</summary>
    internal sealed class SceneCurve
    {
        internal readonly SceneValueKind Kind;
        internal readonly SceneGraph Graph;
        private readonly double[] _times;
        private readonly SceneValue[] _values;
        private readonly string _ease, _before, _after;
        private readonly double _period;
        internal int BufferCount => Graph?.ValueCount ?? 0;

        internal SceneCurve(JsonElement definition, JsonElement signals)
        {
            Kind = SceneGraph.ParseType(SceneJson.Text(definition, "valueType"));
            _before = SceneJson.Text(definition, "before"); _after = SceneJson.Text(definition, "after");
            if (definition.TryGetProperty("periodMs", out JsonElement period)) _period = SceneJson.Number(period, 0);
            if (SceneJson.Text(definition, "kind") == "expression")
            {
                Graph = SceneGraph.Compile(definition, signals, true);
                return;
            }
            JsonElement keys = definition.GetProperty("keys");
            _times = new double[keys.GetArrayLength()]; _values = new SceneValue[keys.GetArrayLength()];
            _ease = SceneJson.Text(definition, "ease");
            for (int i = 0; i < _times.Length; i++)
            {
                _times[i] = SceneJson.Number(keys[i].GetProperty("timeMs"), 0);
                _values[i] = SceneValue.FromJson(keys[i].GetProperty("value"), Kind);
            }
        }

        internal SceneValue Evaluate(double localMs, ISceneSignalSnapshot signals, SceneValue[] values)
        {
            if (Graph != null) return Graph.Evaluate(signals, values);
            double time = localMs;
            if (time < _times[0] || time > _times[_times.Length - 1])
            {
                string policy = time < _times[0] ? _before : _after;
                if (policy == "zero") return Kind == SceneValueKind.Vec4 || Kind == SceneValueKind.Color
                    ? SceneValue.Vector(0, 0, 0, 0, Kind) : SceneValue.Number(0, Kind);
                if (policy == "loop")
                {
                    double relative = time - _times[0];
                    time = _times[0] + relative - Math.Floor(relative / _period) * _period;
                }
            }
            if (time <= _times[0]) return _values[0];
            int index = Array.BinarySearch(_times, time);
            if (index >= 0) return _values[index];
            int right = ~index;
            if (right >= _times.Length) return _values[_values.Length - 1];
            double u = SceneGraph.Ease(_ease, (time - _times[right - 1]) / (_times[right] - _times[right - 1]));
            return Interpolate(_values[right - 1], _values[right], u);
        }

        internal static SceneValue Interpolate(SceneValue a, SceneValue b, double u)
        {
            SceneJson.Require(a.Kind == b.Kind, "曲线端点类型不符");
            if (a.Kind == SceneValueKind.Vec4 || a.Kind == SceneValueKind.Color)
                return SceneValue.Vector(a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u,
                    a.Z + (b.Z - a.Z) * u, a.W + (b.W - a.W) * u, a.Kind);
            return SceneValue.Number(a.X + (b.X - a.X) * u, a.Kind);
        }
    }
}
