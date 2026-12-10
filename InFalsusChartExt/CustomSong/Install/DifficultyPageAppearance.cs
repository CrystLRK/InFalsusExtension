using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Install;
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
using Text = Il2CppFastText.FastText;
using Family = Il2CppFastText.Data.FastTextFontFamily;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
using Str;
using Text = FastText.FastText;
using Family = FastText.Data.FastTextFontFamily;
#endif

namespace InFalsusChartExt
{
    internal static class DifficultyPageAppearance
    {
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";
        private static readonly Dictionary<int, Decoration> Decorations = new();
        private static readonly DifficultyFrameMaterials Frames = new();
        private static readonly DifficultyFrameMaterials GameplayMaterials = new();
        private static readonly List<GameplayLabel> GameplayLabels = new();
        private static DifficultyFrameMaterials.Binding _gameplayBadge;
        private static int _gameplayScene;
        private static UnityAction<Scene> _unloaded;
        private static double _nextLanguageRead;
        private static int _pageLanguage = -1;
        private static bool _warned;

        internal static void TickLocalization()
        {
            if (!SongSelectDifficultyAppearance.HasBinding && Decorations.Count == 0) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < _nextLanguageRead) return;
            _nextLanguageRead = now + 0.25;
            int language;
            try { language = CustomSongSchema.LanguageIndex((int)Strings.GetCurrentLocalization()); }
            catch (Exception error) { Warn(error); return; }

            SongSelectDifficultyAppearance.RefreshLanguage(language);
            if (_pageLanguage == language) return;
            _pageLanguage = language;
            var library = CustomSongRuntime.Installed;
            foreach (var pair in Decorations)
            {
                var owned = pair.Value;
                try
                {
                    if (owned.Rating == null) ClearDecoration(pair.Key);
                    else if (owned.IsCurrent(library)) owned.RefreshLabel(language);
                    else owned.DisposeLabel();
                }
                catch (Exception error) { Warn(error); }
            }
        }

        internal static void RefreshPack(PackSongCardMember card, DataAccess access)
        {
            var library = CustomSongRuntime.Installed;
            if (library == null && Decorations.Count == 0) return;
            try
            {
                if (card == null || !IsSupported()) return;
                int id = card.GetInstanceID();
                var node = card.ratingText;
                var selection = card._if;
                if (card._zf || selection == null ||
                    !TryGetStyle(library, selection._A.Value, selection._e, out var song, out var chart))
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
                var source = new CaptionSource(library, card, selection._A.Value, chart);
                Decorate(id, node, badge, original, source, results: false);
            }
            catch (Exception error) { Warn(error); }
        }

        internal static void ClearPack(PackSongCardMember card)
        {
            if (Decorations.Count == 0) return;
            try { if (card != null) ClearDecoration(card.GetInstanceID()); }
            catch (Exception error) { Warn(error); }
        }

        internal static void BeforeFrameBinding(Component owner)
        {
            if (Decorations.Count == 0 || owner == null) return;
            try
            {
                if (Decorations.TryGetValue(owner.GetInstanceID(), out var decoration))
                {
                    decoration.DisposeFrame();
                    decoration.DisposeRating();
                }
            }
            catch (Exception error) { Warn(error); }
        }

        internal static void RefreshResults(ResultsJacketContainer container, ushort? replaySongId = null,
            ChartDifficultyFlag replayDifficulty = default)
        {
            var library = CustomSongRuntime.Installed;
            if (library == null && Decorations.Count == 0) return;
            try
            {
                if (container == null || !IsSupported()) return;
                int id = container.GetInstanceID();
                ushort songId = replaySongId.GetValueOrDefault();
                var difficulty = replayDifficulty;
                if (!replaySongId.HasValue)
                {
                    var result = ResultsScene._gq;
                    songId = result.SongId.Value;
                    difficulty = result.Difficulty;
                }
                if (!TryGetStyle(library, songId, difficulty, out _, out var chart))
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
                var frame = container.frame;
                if (frame != null && frame.transform.parent != container.transform) frame = null;
                var material = chart.Appearance.TitleColor.HasValue
                    ? container.resultsSceneAssets?._SM(difficulty) : null;
                var source = new CaptionSource(library, container, songId, chart);
                Decorate(id, node, frame, material, source, results: true);
            }
            catch (Exception error) { Warn(error); }
        }

        internal static void Dispose()
        {
            var handler = _unloaded;
            _unloaded = null;
            try { if (handler != null) SceneManager.remove_sceneUnloaded(handler); }
            catch (Exception error) { Warn(error); }
            ClearGameplay();
            foreach (var pair in Decorations) DisposeDecoration(pair.Value);
            Decorations.Clear();
            Frames.ClearSources();
            _pageLanguage = -1;
            _nextLanguageRead = 0;
        }

        internal static void ApplyGameplay(GameScene target, CustomChartPlan chart)
        {
            ClearGameplay();
            var style = chart?.Appearance;
            if (style == null) return;
            try
            {
                if (target == null || !IsSupported()) return;
                var hud = target.songInfoContainer;
                var scene = target.gameObject.scene;
                if (hud == null || !scene.IsValid() || hud.gameObject.scene.handle != scene.handle) return;

                EnsureUnload();
                _gameplayScene = scene.handle;
                var labels = hud.difficultyNameText;
                if (style.HasShortName && labels != null)
                {
                    int language = CustomSongSchema.LanguageIndex((int)Strings.GetCurrentLocalization());
                    string shortName = style.ReadName(language, abbreviated: true);
                    for (int i = 0; shortName != null && i < labels.Length; i++)
                    {
                        var label = labels[i];
                        if (label == null || label.gameObject.scene.handle != scene.handle) continue;
                        var fallback = SongTitleFontFallback.SelectForText(label, shortName);
                        GameplayLabels.Add(new GameplayLabel(label, label.textParameters,
                            label.FontFamilyAsset, fallback, shortName));
                        if (fallback != null) label.SetFontFamilyAsset(fallback);
                        var display = TextParameters.CreateDirectString(shortName);
                        label.SetText(ref display);
                    }
                }

                if (style.TitleColor is not DifficultyTitleRgb rgb) return;
                var badge = hud.difficultyBacking;
                var bases = hud.difficultyBackingMaterials;
                if (badge == null || badge.gameObject.scene.handle != scene.handle ||
                    bases == null || (uint)chart.Slot >= bases.Length) return;

                _gameplayBadge = GameplayMaterials.BindLayer(badge, bases[chart.Slot], chart.Slot, rgb, neutral: true);
            }
            catch (Exception error) { ClearGameplay(); Warn(error); }
        }

        private static void ClearGameplay()
        {
            _gameplayBadge?.Dispose();
            _gameplayBadge = null;
            _gameplayScene = 0;
            GameplayMaterials.ClearSources();
            foreach (var saved in GameplayLabels)
            {
                try
                {
                    var text = saved.Text;
                    if (text == null) continue;
                    if (saved.Fallback != null && text.FontFamilyAsset == saved.Fallback)
                        text.SetFontFamilyAsset(saved.OriginalFamily);
                    var current = text.textParameters;
                    if (current.Key != Strings.Key.NONE || current.Layout != TextParameters.ParameterLayout.DirectString ||
                        current.Param0_String != saved.Name) continue;
                    var original = saved.Original;
                    text.SetText(ref original);
                }
                catch (Exception error) { Warn(error); }
            }
            GameplayLabels.Clear();
        }

        private readonly record struct GameplayLabel(Text Text, TextParameters Original, Family OriginalFamily,
            Family Fallback, string Name);

        private static bool IsSupported()
        {
            var build = BuildProfile.Current;
            return string.Equals(build.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(build.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryGetStyle(InstalledCustomLibrary library, ushort id,
            ChartDifficultyFlag difficulty, out CustomSongPlan song, out CustomChartPlan chart)
        {
            song = null;
            chart = null;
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
            CaptionSource source, bool results)
        {
            if (rating == null) { ClearDecoration(id); return; }
            int language = CustomSongSchema.LanguageIndex((int)Strings.GetCurrentLocalization());
            string value = source.Chart.Appearance.ReadName(language, abbreviated: !results);
            var rgb = source.Chart.Appearance.TitleColor;
            if (value == null && (!rgb.HasValue || (results && (frame == null || original == null))))
            {
                ClearDecoration(id);
                return;
            }
            if (Decorations.TryGetValue(id, out var owned) &&
                (owned.Rating != rating || owned.Source.Owner != source.Owner))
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
                Decorations[id] = owned = new Decoration(rating, scene.handle, results);
            }
            owned.Source = source;
            if (!results && rgb.HasValue && owned.RatingColor.Node == null)
                owned.RatingColor = DifficultyFrameMaterials.TintRatingText(rating, rgb.Value);
            owned.SetLabel(value);

            if (!rgb.HasValue || owned.Frame?.Matches(frame, original, rgb.Value) != true)
            {
                owned.DisposeFrame();
                try
                {
                    if (rgb.HasValue) owned.Frame = Frames.Bind(frame, original, source.Chart.Slot, results, rgb.Value);
                }
                catch (Exception error) { Warn(error); }
            }
            if (owned.Label == null && owned.Frame == null && owned.RatingColor.Node == null)
                Decorations.Remove(id);
        }

        private static void OnUnloaded(Scene scene)
        {
            if (_gameplayScene == scene.handle) ClearGameplay();
            foreach (var pair in Decorations)
                if (pair.Value.Scene == scene.handle) ClearDecoration(pair.Key);
            if (Decorations.Count == 0) Frames.ClearSources();
        }

        private static void EnsureUnload()
        {
            if (_unloaded != null) return;
            var handler = DelegateSupport.ConvertDelegate<UnityAction<Scene>>(new Action<Scene>(OnUnloaded));
            SceneManager.add_sceneUnloaded(handler);
            _unloaded = handler;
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
            owned.DisposeRating();
        }

        private sealed class Decoration
        {
            internal readonly Constrained2D Rating;
            internal readonly int Scene;
            private readonly bool _results;
            internal CaptionSource Source;
            internal DifficultyPageLabel Label;
            internal DifficultyFrameMaterials.Binding Frame;
            internal DifficultyFrameMaterials.ColorBinding RatingColor;

            internal Decoration(Constrained2D rating, int scene, bool results)
            {
                Rating = rating;
                Scene = scene;
                _results = results;
            }

            internal bool IsCurrent(InstalledCustomLibrary library)
            {
                if (!ReferenceEquals(Source.Library, library) || Source.Owner == null) return false;
                if (Source.Owner is PackSongCardMember card)
                {
                    var selection = card._if;
                    return !card._zf && card.ratingText == Rating && selection != null &&
                        selection._A.Value == Source.SongId && selection._e == Source.Chart.Difficulty;
                }
                if (Source.Owner is ResultsJacketContainer container)
                {
                    var result = ResultsScene._gq;
                    var nodes = container.textsC2d;
                    var text = Rating._i;
                    return result.SongId.Value == Source.SongId && result.Difficulty == Source.Chart.Difficulty &&
                        nodes != null && nodes.Length == 2 && nodes[0] == Rating &&
                        text != null && text.textParameters.Key != Strings.Key.QuestionMark;
                }
                return false;
            }

            internal void RefreshLabel(int language) =>
                SetLabel(Source.Chart.Appearance.ReadName(language, abbreviated: !_results));

            internal void SetLabel(string value)
            {
                Color? color = !_results && Source.Chart.Appearance.TitleColor is DifficultyTitleRgb rgb
                    ? DifficultyFrameMaterials.ThemeTextColor(rgb, 1f) : null;
                if (Label?.Matches(Rating, value, color) == true) return;
                DisposeLabel();
                try
                {
                    if (value != null) Label = DifficultyPageLabel.Create(Rating, value, _results, color);
                }
                catch (Exception error) { Warn(error); }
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

            internal void DisposeRating()
            {
                RatingColor.Dispose();
                RatingColor = default;
            }
        }

        private static void Warn(Exception error)
        {
            if (_warned) return;
            _warned = true;
            ChartExtMod.Log.Warning("[CustomSong] difficulty page color: " + error.Message);
        }

        private readonly record struct CaptionSource(InstalledCustomLibrary Library, Component Owner, ushort SongId,
            CustomChartPlan Chart);
    }
}
