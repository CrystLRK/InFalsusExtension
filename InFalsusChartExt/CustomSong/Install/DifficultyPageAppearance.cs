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
        private static readonly Dictionary<int, Decoration> Decorations = new();
        private static readonly DifficultyFrameMaterials Frames = new();
        private static UnityAction<Scene> _unloaded;
        private static int _sweepAt = 64;
        private static bool _warned;

        internal static void RefreshPack(PackSongCardMember card, DataAccess access)
        {
            if (CustomSongRuntime.Installed == null && Painted.Count == 0 && Decorations.Count == 0) return;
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
                var selection = card._if;
                if (card._zf || selection == null ||
                    !TryGetStyle(selection._A.Value, selection._e, out var song, out var chart))
                {
                    ClearDecoration(id);
                    return;
                }
                var info = selection._a;
                if (!string.Equals(info.BaseName, song.BaseName, StringComparison.Ordinal) ||
                    access == null || Il2Cpp_K._NH._CEb == null ||
                    (byte)Il2Cpp_K._NH._CEb._UoA(access, ref info, selection._e, (Il2Cpp_K._nH)255) != 2)
                {
                    ClearDecoration(id);
                    return;
                }
                var style = chart.Appearance;
                if (style.TitleColor is DifficultyTitleRgb color) Paint(id, node, color);

                Constrained2D badge = null;
                Material original = null;
                var badges = card.difficultyBasedObjectsManager?.objectList;
                if (style.TitleColor.HasValue && badges != null && badges.Length == 1)
                {
                    var badgeRecord = badges[0];
                    badge = badgeRecord?.ObjectC2d;
                    var materials = badgeRecord?.Materials;
                    if (badge == null || badge.transform.parent != card.transform ||
                        materials == null || materials.Length != 4)
                        badge = null;
                    else
                        original = materials[chart.Slot];
                }
                Decorate(id, node, badge, original, chart, results: false);
            }
            catch (Exception error) { Warn(error); }
        }

        internal static void ClearPack(PackSongCardMember card)
        {
            if (Painted.Count == 0 && Decorations.Count == 0) return;
            try { if (card != null) Release(card.GetInstanceID()); }
            catch (Exception error) { Warn(error); }
        }

        internal static void RefreshResults(ResultsJacketContainer container)
        {
            if (CustomSongRuntime.Installed == null && Painted.Count == 0 && Decorations.Count == 0) return;
            try
            {
                if (container == null || !IsSupported()) return;
                int id = container.GetInstanceID();
                if (!RestoreRating(id)) return;

                // The only native _wm caller supplies both fields from this result.
                var result = ResultsScene._gq;
                if (!TryGetStyle(result.SongId.Value, result.Difficulty, out _, out var chart))
                {
                    ClearDecoration(id);
                    return;
                }
                var nodes = container.textsC2d;
                var texts = container.texts;
                if (nodes == null || nodes.Length != 2 || texts == null || texts.Length != 2)
                {
                    ClearDecoration(id);
                    return;
                }
                var node = nodes[0];
                var text = texts[0];
                if (node == null || text == null || node._i != text || texts[1] == text ||
                    text.textParameters.Key == Strings.Key.QuestionMark)
                {
                    ClearDecoration(id);
                    return;
                }
                if (chart.Appearance.TitleColor is DifficultyTitleRgb color) Paint(id, node, color);
                var frame = container.frame;
                if (frame != null && frame.transform.parent != container.transform) frame = null;
                var material = chart.Appearance.TitleColor.HasValue
                    ? container.resultsSceneAssets?._SM(result.Difficulty) : null;
                Decorate(id, node, frame, material, chart, results: true);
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
            foreach (var pair in Decorations) DisposeDecoration(pair.Value);
            Decorations.Clear();
            Frames.ClearSources();
            _sweepAt = 64;
        }

        private static bool IsSupported()
        {
            var build = BuildProfile.Current;
            return string.Equals(build.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(build.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryGetStyle(ushort id, ChartDifficultyFlag difficulty, out CustomSongPlan song,
            out CustomChartPlan chart)
        {
            song = null;
            chart = null;
            var library = CustomSongRuntime.Installed;
            if (library == null || !library.TryGetSongByRuntimeId(id, out song)) return false;
            for (int i = 0; i < song.Charts.Count; i++)
            {
                var candidate = song.Charts[i];
                if (candidate.Difficulty == difficulty && candidate.Appearance != null &&
                    (uint)candidate.Slot < CustomSongSchema.DifficultyCount)
                {
                    chart = candidate;
                    return true;
                }
            }
            return false;
        }

        private static void Decorate(int id, Constrained2D rating, Constrained2D frame, Material original,
            CustomChartPlan chart, bool results)
        {
            if (rating == null) { ClearDecoration(id); return; }
            int language = CustomSongSchema.LanguageIndex((int)Strings.GetCurrentLocalization());
            string value = chart.Appearance.ReadName(language, abbreviated: !results);
            var rgb = chart.Appearance.TitleColor;
            if (value == null && (frame == null || original == null || !rgb.HasValue))
            {
                ClearDecoration(id);
                return;
            }
            if (Decorations.TryGetValue(id, out var owned) && owned.Rating != rating)
            {
                ClearDecoration(id);
                owned = null;
            }
            if (owned == null)
            {
                if (Decorations.Count >= 128)
                {
                    foreach (var pair in Decorations)
                        if (pair.Value.Rating == null) ClearDecoration(pair.Key);
                    if (Decorations.Count >= 128) return;
                }
                Scene scene = rating.gameObject.scene;
                if (!scene.IsValid()) return;
                EnsureUnload();
                Decorations[id] = owned = new Decoration(rating, scene.handle);
            }
            if (owned.Label?.Matches(rating, value) != true)
            {
                owned.DisposeLabel();
                try
                {
                    if (value != null) owned.Label = DifficultyPageLabel.Create(rating, value, results);
                }
                catch (Exception error) { Warn(error); }
            }

            if (!rgb.HasValue || owned.Frame?.Matches(frame, original, rgb.Value) != true)
            {
                owned.DisposeFrame();
                try
                {
                    if (rgb.HasValue) owned.Frame = Frames.Bind(frame, original, chart.Slot, results, rgb.Value);
                }
                catch (Exception error) { Warn(error); }
            }
            if (owned.Label == null && owned.Frame == null) Decorations.Remove(id);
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
            EnsureUnload();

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
            foreach (var pair in Decorations)
                if (pair.Value.Scene == scene.handle) ClearDecoration(pair.Key);
            if (Decorations.Count == 0) Frames.ClearSources();
            _sweepAt = Painted.Count + 64;
        }

        private static void EnsureUnload()
        {
            if (_unloaded != null) return;
            var handler = DelegateSupport.ConvertDelegate<UnityAction<Scene>>(new Action<Scene>(OnUnloaded));
            SceneManager.add_sceneUnloaded(handler);
            _unloaded = handler;
        }

        private static bool Release(int id)
        {
            ClearDecoration(id);
            return RestoreRating(id);
        }

        private static bool RestoreRating(int id)
        {
            if (Painted.TryGetValue(id, out var paint) && !Restore(paint)) return false;
            Painted.Remove(id);
            return true;
        }

        private static void ClearDecoration(int id)
        {
            if (Decorations.Remove(id, out var owned)) DisposeDecoration(owned);
        }

        private static void DisposeDecoration(Decoration owned)
        {
            try { owned.DisposeLabel(); }
            catch (Exception error) { Warn(error); }
            try { owned.DisposeFrame(); }
            catch (Exception error) { Warn(error); }
        }

        private sealed class Decoration
        {
            internal readonly Constrained2D Rating;
            internal readonly int Scene;
            internal DifficultyPageLabel Label;
            internal DifficultyFrameMaterials.Binding Frame;

            internal Decoration(Constrained2D rating, int scene)
            {
                Rating = rating;
                Scene = scene;
            }

            internal void DisposeLabel()
            {
                var label = Label;
                Label = null;
                label?.Dispose();
            }

            internal void DisposeFrame()
            {
                var frame = Frame;
                Frame = null;
                frame?.Dispose();
            }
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
