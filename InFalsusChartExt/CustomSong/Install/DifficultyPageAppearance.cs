using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Common;
using Il2CppStr;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
using Str;
#endif

namespace InFalsusChartExt
{
    internal static class DifficultyPageAppearance
    {
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";
        private static readonly Dictionary<int, RatingColor> Painted = new();
        private static UnityAction<Scene> _unloaded;
        private static int _sweepAt = 64;
        private static bool _warned;

        internal static void RefreshPack(PackSongCardMember card, DataAccess access)
        {
            if (CustomSongRuntime.Installed == null && Painted.Count == 0) return;
            try
            {
                if (card == null || !IsSupported()) return;
                int id = card.GetInstanceID();
                var node = card.ratingText;
                // _qc already ran _Pc, which replaced this node's native color.
                if (Painted.TryGetValue(id, out var prior))
                {
                    if (prior.Node != node && !Release(id)) return;
                    Painted.Remove(id);
                }
                if (card._zf) return;
                var selection = card._if;
                if (selection == null || !TryGetColor(selection._A.Value, selection._e, out var song, out var color))
                    return;
                var info = selection._a;
                if (!string.Equals(info.BaseName, song.BaseName, StringComparison.Ordinal) ||
                    access == null || Il2Cpp_K._NH._CEb == null ||
                    (byte)Il2Cpp_K._NH._CEb._UoA(access, ref info, selection._e, (Il2Cpp_K._nH)255) != 2)
                    return;
                Paint(id, node, color);
            }
            catch (Exception error) { Warn(error); }
        }

        internal static void ClearPack(PackSongCardMember card)
        {
            if (Painted.Count == 0) return;
            try { if (card != null) Release(card.GetInstanceID()); }
            catch (Exception error) { Warn(error); }
        }

        internal static void RefreshResults(ResultsJacketContainer container)
        {
            if (CustomSongRuntime.Installed == null && Painted.Count == 0) return;
            try
            {
                if (container == null || !IsSupported()) return;
                int id = container.GetInstanceID();
                if (!Release(id)) return;

                // The only native _wm caller supplies both fields from this result.
                var result = ResultsScene._gq;
                if (!TryGetColor(result.SongId.Value, result.Difficulty, out _, out var color)) return;
                var nodes = container.textsC2d;
                var texts = container.texts;
                if (nodes == null || nodes.Length != 2 || texts == null || texts.Length != 2) return;
                var node = nodes[0];
                var text = texts[0];
                if (node == null || text == null || node._i != text || texts[1] == text ||
                    text.textParameters.Key == Strings.Key.QuestionMark)
                    return;
                Paint(id, node, color);
            }
            catch (Exception error) { Warn(error); }
        }

        internal static void Dispose()
        {
            var handler = _unloaded;
            _unloaded = null;
            try { if (handler != null) SceneManager.remove_sceneUnloaded(handler); }
            catch (Exception error) { Warn(error); }
            foreach (var pair in Painted) Restore(pair.Value);
            Painted.Clear();
            _sweepAt = 64;
        }

        private static bool IsSupported()
        {
            var build = BuildProfile.Current;
            return string.Equals(build.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(build.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryGetColor(ushort id, ChartDifficultyFlag difficulty, out CustomSongPlan song,
            out DifficultyTitleRgb color)
        {
            song = null;
            color = default;
            var library = CustomSongRuntime.Installed;
            if (library == null || !library.TryGetSongByRuntimeId(id, out song)) return false;
            for (int i = 0; i < song.Charts.Count; i++)
            {
                var chart = song.Charts[i];
                if (chart.Difficulty == difficulty && chart.Appearance?.TitleColor is DifficultyTitleRgb rgb)
                {
                    color = rgb;
                    return true;
                }
            }
            return false;
        }

        private static void Paint(int id, Constrained2D node, DifficultyTitleRgb rgb)
        {
            if (node == null || node._d != Constrained2DType.FastText || node._i == null) return;
            var transform = node.constrained2DTransform;
            if (transform.disableColor || transform.typeSpecificExtraScale.x > 0.5f) return;
            Scene owner = node.gameObject.scene;
            if (!owner.IsValid()) return;
            var color = new Color(rgb.Red / 255f, rgb.Green / 255f, rgb.Blue / 255f);
            Color original = node._E;
            if (SameRgb(original, color)) return;
            if (_unloaded == null)
            {
                var handler = DelegateSupport.ConvertDelegate<UnityAction<Scene>>(new Action<Scene>(OnUnloaded));
                SceneManager.add_sceneUnloaded(handler);
                _unloaded = handler;
            }

            if (Painted.Count >= _sweepAt)
            {
                // Dictionary.Remove preserves .NET 6 enumerators.
                foreach (var pair in Painted)
                    if (pair.Value.Node == null) Painted.Remove(pair.Key);
                _sweepAt = Painted.Count + 64;
            }
            Painted[id] = new RatingColor(node, owner.handle, original, color);
            try { SetRgb(node, color); }
            catch (Exception error)
            {
                Release(id);
                Warn(error);
            }
        }

        private static void OnUnloaded(Scene scene)
        {
            foreach (var pair in Painted)
            {
                if (pair.Value.Scene != scene.handle) continue;
                Restore(pair.Value);
                Painted.Remove(pair.Key);
            }
            _sweepAt = Painted.Count + 64;
        }

        private static bool Release(int id)
        {
            if (Painted.TryGetValue(id, out var paint) && !Restore(paint)) return false;
            Painted.Remove(id);
            return true;
        }

        private static bool Restore(RatingColor paint)
        {
            try
            {
                if (paint.Node != null && SameRgb(paint.Node._E, paint.Applied))
                    SetRgb(paint.Node, paint.Original);
                return true;
            }
            catch (Exception error)
            {
                Warn(error);
                return false;
            }
        }

        private static void SetRgb(Constrained2D node, Color color) =>
            node._grA(color.r, color.g, color.b);

        private static bool SameRgb(Color left, Color right) =>
            left.r == right.r && left.g == right.g && left.b == right.b;

        private static void Warn(Exception error)
        {
            if (_warned) return;
            _warned = true;
            ChartExtMod.Log.Warning("[CustomSong] difficulty page color: " + error.Message);
        }

        private readonly record struct RatingColor(Constrained2D Node, int Scene, Color Original, Color Applied);
    }
}
