using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Failure-only bounded context. No sampling, readbacks, files or polling.</summary>
    internal static class TrackFadeFailureContext
    {
        private static readonly HashSet<(int Renderer, int Material)> Reported = new();
        private static int _count;
        private static bool _summary;
        private static int _generation = -1, _owner;

        internal static void Reset(int generation, int owner)
        {
            if (_generation == generation && _owner == owner) return;
            if (_generation != generation)
            {
                Reported.Clear(); _count = 0; _summary = false;
            }
            _generation = generation; _owner = owner;
        }

        internal static void Report(MeshRenderer renderer, Material source, float alpha, string reason)
        {
            if (_count >= 32)
            {
                if (!_summary)
                {
                    _summary = true;
                    ChartExtMod.Log.Error("[ChartExt] trackdisplay failure context limit reached (32)");
                }
                return;
            }
            try
            {
                var key = (renderer == null ? 0 : renderer.GetInstanceID(), source == null ? 0 : source.GetInstanceID());
                if (!Reported.Add(key)) return;
                _count++;
                string path = "<missing>";
                if (renderer != null)
                {
                    var names = new List<string>(); Transform t = renderer.transform;
                    for (int i = 0; t != null && i < 64; i++, t = t.parent) names.Add(t.name);
                    names.Reverse(); path = string.Join("/", names);
                }
                var native = source == null ? null : source.shaderKeywords;
                var keywords = new string[native?.Length ?? 0];
                for (int i = 0; i < keywords.Length; i++) keywords[i] = native[i];
                string shader = source != null && source.shader != null ? source.shader.name : "<missing>";
                ChartExtMod.Log.Error(Ascii("[ChartExt] trackdisplay material rejected: " + reason +
                    "; renderer=" + path + "; material=" + (source == null ? "<missing>" : source.name) +
                    "; shader=" + shader + "; keywords=[" + string.Join(",", keywords) + "]" +
                    "; alpha=" + alpha.ToString("R", System.Globalization.CultureInfo.InvariantCulture) +
                    "; generation=" + _generation + "; owner=" + _owner));
            }
            catch
            {
                if (_count++ < 32) ChartExtMod.Log.Error("[ChartExt] trackdisplay failure context unavailable");
            }
        }

        internal static string Ascii(string value)
        {
            var text = new StringBuilder(value.Length);
            foreach (char c in value)
                if (c >= 32 && c <= 126) text.Append(c);
                else text.Append("\\u").Append(((int)c).ToString("X4"));
            return text.ToString();
        }
    }
}
