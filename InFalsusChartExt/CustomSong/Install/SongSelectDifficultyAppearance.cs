using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.SongSelect;
using Il2Cppifapp.Game.UI.Common;
using Il2CppStr;
using Text = Il2CppFastText.FastText;
using Family = Il2CppFastText.Data.FastTextFontFamily;
#elif BEPINEX
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.SongSelect;
using ifapp.Game.UI.Common;
using Str;
using Text = FastText.FastText;
using Family = FastText.Data.FastTextFontFamily;
#endif

namespace InFalsusChartExt.CustomSong.Install
{
    internal static class SongSelectDifficultyAppearance
    {
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";
        private static readonly Strings.Key[] Abbreviations =
        {
            Strings.Key.MIN, Strings.Key.EVO, Strings.Key.ULT, Strings.Key.FBD,
        };
        private static readonly string[] SelectedBackings =
        {
            "btn-difficultyselect-easy", "btn-difficultyselect-medium",
            "btn-difficultyselect-hard", "btn-difficultyselect-xtreme",
        };
        private static readonly DifficultyFrameMaterials SmallMaterials = new();
        private static readonly Dictionary<int, SmallCardBinding> SmallCards = new();
        private readonly record struct SmallCardBinding(int Handle, DifficultyFrameMaterials.Binding Layer,
            DifficultyFrameMaterials.ColorBinding Rating)
        {
            internal void Dispose()
            {
                try { Layer?.Dispose(); }
                finally { Rating.Dispose(); }
            }
        }

        private static SceneBinding _active;
        private static UnityAction<Scene> _unloaded;
        private static bool _warned;

        internal static bool HasBinding => _active != null;

        internal static void RefreshLanguage(int language)
        {
            var active = _active;
            if (active == null || !active.OwnsLibrary(CustomSongRuntime.Installed)) return;
            Refresh(active.Scene, active.SongId, language);
        }

        internal static void Refresh(SongSelectScene scene, ushort songId) => Refresh(scene, songId, null);

        private static void Refresh(SongSelectScene scene, ushort songId, int? observedLanguage)
        {
            var library = CustomSongRuntime.Installed;
            if (_active == null && library == null) return;
            try
            {
                CustomSongPlan song = null;
                library?.TryGetSongByRuntimeId(songId, out song);
                if (_active == null && (song == null || !HasAppearance(song))) return;
                if (scene == null || scene._sr.Value != songId) return;
                int language = observedLanguage ??
                    CustomSongSchema.LanguageIndex((int)Strings.GetCurrentLocalization());
                if (_active != null && !_active.Matches(scene, library, songId, language))
                {
                    if (!_active.Restore()) return;
                    _active = null;
                }
                if (song == null) return;
                if (_active == null)
                {
                    if (!HasAppearance(song) || !IsSupportedBuild()) return;
                    Scene owner = scene.gameObject.scene;
                    if (!owner.IsValid()) return;
                    EnsureUnload();
                    _active = new SceneBinding(scene, owner.handle, library, songId, language);
                }
                _active.Refresh(song);
            }
            catch (Exception error) { Warn(error); }
        }

        internal static void Dispose()
        {
            var handler = _unloaded;
            _unloaded = null;
            try
            {
                if (handler != null) SceneManager.remove_sceneUnloaded(handler);
            }
            catch (Exception error) { Warn(error); }
            _active?.Restore();
            _active = null;
            foreach (var binding in SmallCards.Values) binding.Dispose();
            SmallCards.Clear();
            SmallMaterials.ClearSources();
        }

        private static void OnSceneUnloaded(Scene scene)
        {
            if (_active?.SceneHandle == scene.handle)
            {
                _active.Restore();
                _active = null;
            }
            foreach (var pair in SmallCards)
            {
                if (pair.Value.Handle != scene.handle) continue;
                pair.Value.Dispose();
                SmallCards.Remove(pair.Key);
            }
            if (SmallCards.Count == 0) SmallMaterials.ClearSources();
        }

        private static void EnsureUnload()
        {
            if (_unloaded != null) return;
            var handler = DelegateSupport.ConvertDelegate<UnityAction<Scene>>(
                new Action<Scene>(OnSceneUnloaded));
            SceneManager.add_sceneUnloaded(handler);
            _unloaded = handler;
        }

        internal static void BeforeSelection(SongSelectScene scene)
        {
            try { if (_active != null && _active.Scene == scene) _active.ClearSelectionAccents(); }
            catch (Exception error) { Warn(error); }
        }

        internal static void BeforePlayRebind(MainActionButton button)
        {
            try
            {
                if (_active?.OwnsPlayButton(button) == true)
                    _active.ClearPlayMaterials();
            }
            catch (Exception error) { Warn(error); }
        }

        internal static void AfterPlayRebind(MainActionButton button, ChartDifficultyFlag difficulty)
        {
            try
            {
                var active = _active;
                var library = CustomSongRuntime.Installed;
                if (active?.OwnsPlayButton(button) != true || !active.OwnsLibrary(library) ||
                    active.Scene._sr.Value != active.SongId || active.Scene._Sr != difficulty ||
                    !library.TryGetSongByRuntimeId(active.SongId, out var song))
                    return;
                active.RefreshPlayMaterials(active.FindChart(song), button);
            }
            catch (Exception error) { Warn(error); }
        }

        internal static void BeforeSmallCard(SmallSongCard card)
        {
            try
            {
                if (SmallCards.Count != 0 && card != null && SmallCards.Remove(card.GetInstanceID(), out var prior))
                    prior.Dispose();
            }
            catch (Exception error) { Warn(error); }
        }

        internal static void AfterSmallCard(SmallSongCard card)
        {
            var library = CustomSongRuntime.Installed;
            if (library == null || card == null || SmallCards.Count >= 128 || !IsSupportedBuild()) return;
            try
            {
                var selection = card._py;
                if (selection == null || !library.TryGetSongByRuntimeId(selection._A.Value, out var song) ||
                    !string.Equals(selection._a.BaseName, song.BaseName, StringComparison.Ordinal)) return;
                foreach (var chart in song.Charts)
                {
                    if (chart.Difficulty != selection._e || chart.Appearance?.TitleColor is not DifficultyTitleRgb rgb)
                        continue;
                    Scene scene = card.gameObject.scene;
                    if (!scene.IsValid()) return;
                    EnsureUnload();
                    var binding = SmallMaterials.BindSmallCard(card.difficultyBacking,
                        card.gameResultAssets?._sn(chart.Difficulty), chart.Slot, rgb);
                    var boundCard = new SmallCardBinding(scene.handle, binding, default);
                    try
                    {
                        var rating = card.difficultyLevel;
                        if (rating != null && rating.gameObject.name == "Rating" &&
                            rating.transform.IsChildOf(card.transform))
                            boundCard = boundCard with { Rating = DifficultyFrameMaterials.TintRatingText(rating, rgb) };
                        if (binding != null || boundCard.Rating.Node != null)
                            SmallCards.Add(card.GetInstanceID(), boundCard);
                    }
                    catch
                    {
                        boundCard.Dispose();
                        throw;
                    }
                    return;
                }
            }
            catch (Exception error) { Warn(error); }
        }

        private static bool IsSupportedBuild()
        {
            var build = BuildProfile.Current;
            return string.Equals(build.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(build.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasAppearance(CustomSongPlan song)
        {
            for (int i = 0; i < song.Charts.Count; i++)
            {
                var style = song.Charts[i].Appearance;
                if (style != null && (style.TitleColor.HasValue || style.HasShortName))
                    return true;
            }
            return false;
        }

        private static void Warn(Exception error)
        {
            if (_warned) return;
            _warned = true;
            ChartExtMod.Log.Warning("[CustomSong] difficulty appearance: " + error.Message);
        }

        private sealed class SceneBinding
        {
            private readonly InstalledCustomLibrary _library;
            private readonly SlotBinding[] _slots = new SlotBinding[CustomSongSchema.DifficultyCount];
            private readonly DifficultyFrameMaterials _materials = new();
            private readonly List<DifficultyFrameMaterials.Binding> _accents = new();
            private readonly List<DifficultyFrameMaterials.Binding> _playAccents = new();
            private CustomChartPlan _accentChart;
            private CustomChartPlan _playChart;
            private DifficultyFrameMaterials.ColorBinding _bracket, _cardBacking, _songInfo, _largeRating;
            internal SongSelectScene Scene { get; }
            internal ushort SongId { get; }
            internal int Language { get; }
            internal int SceneHandle { get; }

            internal SceneBinding(SongSelectScene scene, int handle, InstalledCustomLibrary library, ushort song,
                int language)
            {
                Scene = scene;
                SceneHandle = handle;
                _library = library;
                SongId = song;
                Language = language;
            }

            internal bool OwnsLibrary(InstalledCustomLibrary library) => ReferenceEquals(_library, library);

            internal bool Matches(SongSelectScene scene, InstalledCustomLibrary library, ushort song, int language) =>
                Scene == scene && OwnsLibrary(library) && SongId == song && Language == language;

            internal void Refresh(CustomSongPlan song)
            {
                var buttons = Scene.difficultyButtons;
                if (buttons == null || buttons.Length != _slots.Length)
                {
                    Restore();
                    return;
                }
                for (int slot = 0; slot < _slots.Length; slot++)
                {
                    var button = buttons[slot];
                    var control = button == null ? null : button.difficultyButton;
                    // _Sp enables the slot (1), then _MN promotes the selection to 2.
                    if (control == null || (int)control._F is not (1 or 2))
                    {
                        RestoreSlot(slot);
                        continue;
                    }
                    var sideCar = control.sideCar?.TryCast<UIButtonSimpleStatesSideCar>();
                    if (_slots[slot]?.Matches(control, sideCar) == true)
                    {
                        _slots[slot].Apply();
                        continue;
                    }
                    if (!RestoreSlot(slot) || sideCar == null || sideCar.gameObject != control.gameObject)
                        continue;
                    for (int i = 0; i < song.Charts.Count; i++)
                    {
                        var chart = song.Charts[i];
                        if (chart.Slot != slot || chart.Difficulty != button.difficulty || chart.Appearance == null)
                            continue;
                        Bind(slot, control, sideCar, chart.Appearance, button.difficultyNumberTextC2D);
                        break;
                    }
                }
                var current = FindChart(song);
                RefreshAccents(current);
                RefreshPlayMaterials(current, Scene.songSelectPlayButton);
            }

            internal CustomChartPlan FindChart(CustomSongPlan song)
            {
                var difficulty = Scene._Sr;
                foreach (var chart in song.Charts)
                    if (chart.Difficulty == difficulty) return chart;
                return null;
            }

            internal bool OwnsPlayButton(MainActionButton button) =>
                button != null && Scene != null && Scene.songSelectPlayButton == button;

            private void RefreshAccents(CustomChartPlan current)
            {
                if (ReferenceEquals(_accentChart, current) &&
                    _accents.TrueForAll(binding => binding.IsCurrent))
                    return;
                ClearAccents();
                _accentChart = current;
                if (current?.Appearance?.TitleColor is not DifficultyTitleRgb rgb) return;
                int slot = current.Slot;
                var card = Scene.largeSongCard;
                BindAccent(_accents, card?.frame, card?.largeSongCardAssets?._pS(current.Difficulty), slot, rgb);
                if (card != null)
                {
                    _bracket = DifficultyFrameMaterials.TintColor(card.brackets, rgb);
                    _cardBacking = DifficultyFrameMaterials.TintColor(card.backing, rgb);
                    _songInfo = DifficultyFrameMaterials.TintColor(card.selectedSongInfo, rgb);
                    var selection = card._A;
                    var numbers = card.difficultyNumbers;
                    if (selection != null && selection._A.Value == SongId && selection._e == current.Difficulty &&
                        string.Equals(selection._a.BaseName, current.Song.BaseName, StringComparison.Ordinal) &&
                        numbers != null && numbers.Length == 2 && numbers[0] != null &&
                        numbers[0] != numbers[1] && numbers[0].transform.parent == card.transform)
                        _largeRating = DifficultyFrameMaterials.TintRatingText(numbers[0], rgb);
                }
                var bar = Scene.difficultyBarContainer;
                var marker = bar?.targetNotchContainer;
                if (marker == null) return;
                var notch = MaterialAt(bar.gameResultAssets?.DifficultyToNotchBaseMaterials, slot);
                for (int i = 0; i < marker.transform.childCount; i++)
                    BindAccent(_accents, marker.transform.GetChild(i).GetComponent<Constrained2D>(),
                        notch, slot, rgb, neutral: true);
            }

            internal void RefreshPlayMaterials(CustomChartPlan current, MainActionButton play)
            {
                if (ReferenceEquals(_playChart, current) && _playAccents.TrueForAll(binding => binding.IsCurrent))
                    return;
                ClearPlayMaterials();
                if (!OwnsPlayButton(play) || current?.Appearance?.TitleColor is not DifficultyTitleRgb rgb)
                    return;
                _playChart = current;
                int slot = current.Slot;
                var images = play.baseImage;
                var baseMaterial = MaterialAt(play.difficultyToBase, slot);
                if (images != null)
                    for (int i = 0; i < images.Length; i++)
                        BindAccent(_playAccents, images[i], baseMaterial, slot, rgb);
                BindAccent(_playAccents, play.hoverImage, MaterialAt(play.difficultyToHover, slot), slot, rgb);
                // The corners have the same cyan source on every slot.
                BindAccent(_playAccents, play.brackets, MaterialAt(play.difficultyToBrackets, slot), 0, rgb);
            }

            private void BindAccent(List<DifficultyFrameMaterials.Binding> bindings, Constrained2D node,
                Material original, int slot, DifficultyTitleRgb rgb, bool neutral = false)
            {
                var binding = _materials.BindLayer(node, original, slot, rgb, neutral);
                if (binding != null) bindings.Add(binding);
            }

            internal void ClearSelectionAccents()
            {
                foreach (var slot in _slots) slot?.ClearLabelColors();
                ClearAccents();
                ClearPlayMaterials();
            }

            internal void ClearPlayMaterials()
            {
                foreach (var binding in _playAccents) binding.Dispose();
                _playAccents.Clear();
                _playChart = null;
            }

            private void ClearAccents()
            {
                foreach (var binding in _accents) binding.Dispose();
                _accents.Clear();
                _accentChart = null;
                _bracket.Dispose();
                _cardBacking.Dispose();
                _songInfo.Dispose();
                _largeRating.Dispose();
                _bracket = _cardBacking = _songInfo = _largeRating = default;
            }

            private void Bind(int slot, UIButton control, UIButtonSimpleStatesSideCar sideCar, DifficultyAppearance style,
                Il2CppReferenceArray<Constrained2D> rating)
            {
                string shortName = style.ReadName(Language, abbreviated: true);
                var rgb = style.TitleColor;
                if (shortName == null && !rgb.HasValue) return;

                var key = Abbreviations[slot];
                var ordinary = FindLabel(sideCar.activeObjects, control.transform, key);
                var selected = FindLabel(sideCar.selectedObjects, control.transform, key);
                var hover = FindLabel(sideCar.activeHoverObjects, control.transform, key);
                if (!rgb.HasValue && (!ordinary.IsAlive || !selected.IsAlive || ordinary.Text == selected.Text)) return;
                var binding = new SlotBinding(control, sideCar, key, ordinary, selected, hover, shortName, rgb, _materials, slot,
                    rating);
                _slots[slot] = binding;
                try { binding.Apply(); }
                catch (Exception error)
                {
                    RestoreSlot(slot);
                    Warn(error);
                }
            }

            internal bool Restore()
            {
                ClearAccents();
                ClearPlayMaterials();
                bool restored = true;
                for (int i = 0; i < _slots.Length; i++)
                    restored &= RestoreSlot(i);
                _materials.ClearSources();
                return restored;
            }

            private bool RestoreSlot(int slot)
            {
                var binding = _slots[slot];
                // Retry a transient setter failure while the original nodes are still live.
                if (binding != null && !binding.Restore() && !binding.Restore()) return false;
                _slots[slot] = null;
                return true;
            }
        }

        private static Material MaterialAt(Il2CppReferenceArray<Material> array, int slot) =>
            array != null && (uint)slot < array.Length ? array[slot] : null;

        private static Label FindLabel(Il2CppReferenceArray<GameObject> objects, Transform parent, Strings.Key key)
        {
            if (objects == null) return default;
            Label found = default;
            for (int i = 0; i < objects.Length; i++)
            {
                var node = objects[i];
                if (node == null || node.transform.parent != parent) continue;
                var constrained = node.GetComponent(Il2CppType.Of<Constrained2D>())?.TryCast<Constrained2D>();
                if (constrained == null) continue;
                Text text = constrained.constrained2DTransform.fastText;
                if (text == null || text.gameObject != node) continue;
                var parameters = text.textParameters;
                if (parameters.Key != key || parameters.Layout != TextParameters.ParameterLayout.NoParameters)
                    continue;
                if (found.IsAlive) return default;
                found = new Label(constrained, text);
            }
            return found;
        }

        private readonly record struct Label(Constrained2D Node, Text Text)
        {
            internal bool IsAlive => Node != null && Text != null;
        }

        private sealed class SlotBinding
        {
            private readonly UIButton _control;
            private readonly UIButtonSimpleStatesSideCar _sideCar;
            private readonly Strings.Key _key;
            private readonly Label[] _labels;
            private readonly DifficultyFrameMaterials.ColorBinding[] _labelColors;
            private readonly Il2CppReferenceArray<Constrained2D> _rating;
            private readonly DifficultyFrameMaterials.ColorBinding[] _ratingColors;
            private readonly Family[] _originalFamilies, _fallbackFamilies;
            private readonly DifficultyFrameMaterials _materials;
            private readonly int _slot;
            private DifficultyFrameMaterials.Binding _backing, _lockedBacking;
            private readonly string _name;
            private readonly DifficultyTitleRgb? _themeColor;
            private bool _applied;

            internal SlotBinding(UIButton control, UIButtonSimpleStatesSideCar sideCar, Strings.Key key,
                Label ordinary, Label selected, Label hover, string name, DifficultyTitleRgb? rgb,
                DifficultyFrameMaterials materials, int slot, Il2CppReferenceArray<Constrained2D> rating)
            {
                _control = control;
                _sideCar = sideCar;
                _key = key;
                _materials = materials;
                _slot = slot;
                _rating = rating;
                _ratingColors = rgb.HasValue && rating != null
                    ? new DifficultyFrameMaterials.ColorBinding[rating.Length]
                    : Array.Empty<DifficultyFrameMaterials.ColorBinding>();
                if (!ordinary.IsAlive || !selected.IsAlive || ordinary.Text == selected.Text)
                    _labels = Array.Empty<Label>();
                else if (hover.IsAlive && hover.Text != selected.Text && hover.Text != ordinary.Text)
                    _labels = new[] { ordinary, selected, hover };
                else
                    _labels = new[] { ordinary, selected };
                _labelColors = name != null && rgb.HasValue && _labels.Length != 0
                    ? new DifficultyFrameMaterials.ColorBinding[_labels.Length]
                    : Array.Empty<DifficultyFrameMaterials.ColorBinding>();
                _originalFamilies = new Family[_labels.Length];
                _fallbackFamilies = new Family[_labels.Length];
                for (int i = 0; i < _labels.Length; i++)
                {
                    if (name == null) continue;
                    _originalFamilies[i] = _labels[i].Text.FontFamilyAsset;
                    _fallbackFamilies[i] = SongTitleFontFallback.SelectForText(_labels[i].Text, name);
                }
                _name = name;
                _themeColor = rgb;
            }

            internal bool Matches(UIButton control, UIButtonSimpleStatesSideCar sideCar) =>
                _applied && _control == control && _sideCar == sideCar &&
                Array.TrueForAll(_labels, label => label.IsAlive);

            internal void Apply()
            {
                ClearLabelColors();
                for (int i = 0; _name != null && i < _labels.Length; i++)
                {
                    Label label = _labels[i];
                    var current = label.Text.textParameters;
                    var fallback = _fallbackFamilies[i];
                    bool changedFont = fallback != null && label.Text.FontFamilyAsset != fallback;
                    if (changedFont) label.Text.SetFontFamilyAsset(fallback);
                    if (changedFont || current.Key != Strings.Key.NONE ||
                        current.Layout != TextParameters.ParameterLayout.DirectString ||
                        current.Param0_String != _name)
                    {
                        var display = TextParameters.CreateDirectString(_name);
                        label.Text.SetText(ref display);
                    }
                    if (i < _labelColors.Length && _themeColor is DifficultyTitleRgb theme)
                        _labelColors[i] = DifficultyFrameMaterials.TintDifficultyText(label.Node, theme);
                }
                if (_themeColor is DifficultyTitleRgb rgb)
                {
                    for (int i = 0; i < _ratingColors.Length; i++)
                    {
                        var node = _rating[i];
                        if (node != null && node.transform.IsChildOf(_control.transform))
                            _ratingColors[i] = DifficultyFrameMaterials.TintRatingText(node, rgb);
                    }
                    BindBacking(ref _backing, SelectedBackings[_slot], rgb);
                    if (_slot >= 2)
                        BindBacking(ref _lockedBacking, SelectedBackings[_slot] + "-forbiddenknowledge", rgb);
                }
                _applied = true;
            }

            internal void ClearLabelColors()
            {
                for (int i = 0; i < _labelColors.Length; i++)
                {
                    _labelColors[i].Dispose();
                    _labelColors[i] = default;
                }
                for (int i = 0; i < _ratingColors.Length; i++)
                {
                    _ratingColors[i].Dispose();
                    _ratingColors[i] = default;
                }
            }

            private void BindBacking(ref DifficultyFrameMaterials.Binding binding, string name, DifficultyTitleRgb rgb)
            {
                if (binding?.IsCurrent == true) return;
                binding?.Dispose();
                binding = null;
                var root = _control.transform;
                for (int i = 0; i < root.childCount; i++)
                {
                    var child = root.GetChild(i);
                    if (child == null || child.name != name) continue;
                    var node = child.GetComponent<Constrained2D>();
                    if (node == null) return;
                    var original = DifficultyFrameMaterials.SpriteTemplate(node);
                    if (original != null && original.name == name)
                        binding = _materials.BindLayer(node, original, _slot, rgb, bindSpriteSource: true);
                    return;
                }
            }

            internal void ClearMaterial()
            {
                _backing?.Dispose();
                _lockedBacking?.Dispose();
                _backing = null;
                _lockedBacking = null;
            }

            internal bool Restore()
            {
                _applied = false;
                ClearLabelColors();
                ClearMaterial();
                bool restored = true;
                for (int i = 0; i < _labels.Length; i++)
                    restored &= Restore(_labels[i], _originalFamilies[i], _fallbackFamilies[i]);
                return restored;
            }

            private bool Restore(Label label, Family originalFamily, Family fallback)
            {
                bool restored = true;
                try
                {
                    if (_name != null && label.Text != null)
                    {
                        if (fallback != null && label.Text.FontFamilyAsset == fallback)
                            label.Text.SetFontFamilyAsset(originalFamily);
                        var current = label.Text.textParameters;
                        if (current.Key == Strings.Key.NONE &&
                            current.Layout == TextParameters.ParameterLayout.DirectString &&
                            current.Param0_String == _name)
                            label.Text.SetText(_key);
                    }
                }
                catch (Exception error) { Warn(error); restored = false; }
                return restored;
            }

        }
    }
}
