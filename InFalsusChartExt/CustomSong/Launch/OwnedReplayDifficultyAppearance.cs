using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InFalsusChartExt.CustomSong.Discovery;
using UnityEngine;
using Object = UnityEngine.Object;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Common;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Common;
using Text = Il2CppFastText.FastText;
using Family = Il2CppFastText.Data.FastTextFontFamily;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Common;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
using Text = FastText.FastText;
using Family = FastText.Data.FastTextFontFamily;
#endif

namespace InFalsusChartExt
{
    internal sealed class OwnedReplayDifficultyAppearance : IDisposable
    {
        private const int Slots = 4;
        private readonly StorySongTransitionScene _scene;
        private readonly CustomSongPlan _song;
        private readonly DifficultyFrameMaterials _materials = new(cacheSources: false);
        private readonly List<DifficultyFrameMaterials.MaterialCopy> _copies = new();
        private readonly List<Action> _restore = new();
        private readonly List<RatingLabel> _ratingLabels = new();
        private CommonAssets _actionAssets;

        private OwnedReplayDifficultyAppearance(StorySongTransitionScene scene, CustomSongPlan song)
        {
            _scene = scene;
            _song = song;
        }

        internal static OwnedReplayDifficultyAppearance Bind(StorySongTransitionScene scene, CustomSongPlan song)
        {
            var buttons = scene.difficultyButtons;
            if (buttons == null || buttons.Length != Slots) return null;
            var colors = new DifficultyTitleRgb?[Slots];
            var owned = new OwnedReplayDifficultyAppearance(scene, song);
            try
            {
                SceneKey handle = scene.gameObject.scene.IdentityKey();
                foreach (var chart in song.Charts)
                {
                    int slot = chart.Slot;
                    if ((uint)slot >= Slots || (int)chart.Difficulty != 1 << slot) continue;
                    var button = buttons[slot];
                    if (button == null || button.gameObject.scene.IdentityKey() != handle) continue;
                    owned.BindRating(button, chart, handle);
                    if (chart.Appearance?.TitleColor is DifficultyTitleRgb theme)
                    {
                        colors[slot] = theme;
                        owned.BindButton(button, slot, theme);
                    }
                }
                var action = scene.mainActionButton;
                if (action != null && action.gameObject.scene.IdentityKey() == handle)
                    owned.BindAction(action, colors);
                if (owned._restore.Count == 0 && owned._ratingLabels.Count == 0)
                {
                    owned.Dispose();
                    return null;
                }
                owned.Refresh();
                owned.RefreshRatings();
                return owned;
            }
            catch
            {
                owned.Dispose();
                throw;
            }
        }

        private void BindRating(SongTransitionDifficultyButton button, CustomChartPlan chart, SceneKey sceneHandle)
        {
            string value = chart.LevelSectionIndicator;
            if (string.IsNullOrWhiteSpace(value) || value == chart.Rating.ToString(System.Globalization.CultureInfo.InvariantCulture) ||
                button.ratingText == null) return;
            foreach (var node in button.ratingText)
            {
                if (node == null || node.gameObject.scene.IdentityKey() != sceneHandle ||
                    !node.transform.IsChildOf(button.transform)) continue;
                var text = node.GetComponent<Text>();
                if (text != null) _ratingLabels.Add(new RatingLabel(text, node, chart.Rating, value));
            }
        }

        internal void RefreshRatings()
        {
            foreach (var label in _ratingLabels) label.Apply();
        }

        private sealed class RatingLabel
        {
            private readonly Text _text;
            private readonly Constrained2D _node;
            private readonly string _rating;
            private readonly string _value;
            private readonly Family _originalFamily;
            private Family _fallbackFamily;
            private bool _fontResolved;

            internal RatingLabel(Text text, Constrained2D node, int rating, string value)
            {
                _text = text;
                _node = node;
                _rating = rating.ToString(System.Globalization.CultureInfo.InvariantCulture);
                _value = value;
                _originalFamily = text.FontFamilyAsset;
            }

            internal void Apply()
            {
                if (_text == null || _node == null) return;
                var current = _text.textParameters;
                // The game's generic SetText<int> publishes rendered text and
                // leaves a blank direct-string parameter as its placeholder.
                if (!string.IsNullOrEmpty(current.Param0_String) || _text.GetText() != _rating) return;
                if (!_fontResolved)
                {
                    _fallbackFamily = SongTitleFontFallback.SelectForText(_text, _value);
                    _fontResolved = true;
                }
                if (_fallbackFamily != null && _text.FontFamilyAsset != _fallbackFamily)
                    _text.SetFontFamilyAsset(_fallbackFamily);
                OwnedLoadingChartCredit.SubmitText(_text, _value);
                _text.EnsureDirtyFlagsProcessed();
                _node.IfceRef0175();
            }

            internal void RestoreFont()
            {
                if (_text != null && _fallbackFamily != null && _text.FontFamilyAsset == _fallbackFamily)
                    _text.SetFontFamilyAsset(_originalFamily);
            }
        }

        private void BindButton(SongTransitionDifficultyButton button, int slot, DifficultyTitleRgb theme)
        {
            var originalBase = button.difficultyToBackingMaterial;
            var originalAlternate = button.difficultyToBackingSelectedMaterial;
            var originalColors = OptionalAppearance.ReadColors(button);
            if (originalBase == null || originalAlternate == null || originalColors == null ||
                originalBase.Length != Slots || originalAlternate.Length != Slots || originalColors.Length != Slots + 1)
                return;
            if (!CopyPair(originalBase[slot], originalAlternate[slot], slot, theme, out var first, out var second)) return;

            var primary = Copy(originalBase);
            var alternate = Copy(originalAlternate);
            var colors = Copy(originalColors);
            primary[slot] = first;
            alternate[slot] = second;
            colors[slot + 1] = DifficultyFrameMaterials.ThemeTextColor(theme, colors[slot + 1].a);
            _restore.Add(() =>
            {
                if (button == null) return;
                if (button.difficultyToBackingMaterial?.Pointer == primary.Pointer) button.difficultyToBackingMaterial = originalBase;
                if (button.difficultyToBackingSelectedMaterial?.Pointer == alternate.Pointer) button.difficultyToBackingSelectedMaterial = originalAlternate;
                if (OptionalAppearance.ReadColors(button)?.Pointer == colors.Pointer) OptionalAppearance.WriteColors(button, originalColors);
            });
            button.difficultyToBackingMaterial = primary;
            button.difficultyToBackingSelectedMaterial = alternate;
            OptionalAppearance.WriteColors(button, colors);
        }

        private void BindAction(MainActionButton button, DifficultyTitleRgb?[] themes)
        {
            var originalBase = button.difficultyToBase;
            var originalHover = button.difficultyToHover;
            var originalAssets = button.commonAssets;
            if (originalBase == null || originalHover == null || originalAssets == null ||
                originalBase.Length != Slots || originalHover.Length != Slots ||
                originalAssets.DifficultyColors == null || originalAssets.DifficultyColors.Length < Slots ||
                originalAssets.DifficultyShadowColors == null || originalAssets.DifficultyShadowColors.Length < Slots)
                return;

            var primary = Copy(originalBase);
            var hover = Copy(originalHover);
            var text = Copy(originalAssets.DifficultyColors);
            var shadow = Copy(originalAssets.DifficultyShadowColors);
            bool changed = false;
            for (int slot = 0; slot < Slots; slot++)
            {
                if (themes[slot] is not DifficultyTitleRgb theme ||
                    !CopyPair(originalBase[slot], originalHover[slot], slot, theme, out var first, out var second))
                    continue;
                primary[slot] = first;
                hover[slot] = second;
                var originalText = text[slot];
                text[slot] = new ColorPair(DifficultyFrameMaterials.ThemeTextColor(theme, originalText.Top.a),
                    DifficultyFrameMaterials.ThemeTextColor(theme, originalText.Bottom.a));
                var originalShadow = shadow[slot];
                float peak = Mathf.Max(originalShadow.r, Mathf.Max(originalShadow.g, originalShadow.b)) / 255f;
                shadow[slot] = new Color(peak * theme.Red, peak * theme.Green, peak * theme.Blue, originalShadow.a);
                changed = true;
            }
            if (!changed) return;

            var assets = Object.Instantiate(originalAssets);
            _actionAssets = assets;
            assets.DifficultyColors = text;
            assets.DifficultyShadowColors = shadow;
            _restore.Add(() =>
            {
                if (button == null) return;
                if (button.difficultyToBase?.Pointer == primary.Pointer) button.difficultyToBase = originalBase;
                if (button.difficultyToHover?.Pointer == hover.Pointer) button.difficultyToHover = originalHover;
                if (button.commonAssets == assets) button.commonAssets = originalAssets;
            });
            button.difficultyToBase = primary;
            button.difficultyToHover = hover;
            button.commonAssets = assets;
        }

        private bool CopyPair(Material first, Material second, int slot, DifficultyTitleRgb theme,
            out Material primary, out Material alternate)
        {
            primary = null;
            alternate = null;
            var a = _materials.CopyLayer(first, slot, theme);
            if (a == null) return false;
            _copies.Add(a);
            var b = _materials.CopyLayer(second, slot, theme);
            if (b == null)
            {
                _copies.RemoveAt(_copies.Count - 1);
                a.Dispose();
                return false;
            }
            _copies.Add(b);
            primary = a.Material;
            alternate = b.Material;
            return true;
        }

        private void Refresh()
        {
            if (_scene == null || !_scene.gameObject.scene.isLoaded) return;
            var payload = StorySongTransitionScene.IfceRef0176;
            if (payload == null || payload.IfceRef0070.Id.Value != _song.RuntimeSongId ||
                !string.Equals(payload.IfceRef0070.BaseName, _song.BaseName, StringComparison.Ordinal))
                return;
            var difficulty = StorySongTransitionScene.IfceRef0174();
            if ((int)difficulty is not (1 or 2 or 4 or 8)) return;
            var buttons = _scene.difficultyButtons;
            if (_scene.IfceRef0173() || (buttons != null && buttons.Length == Slots && buttons[0] != null && buttons[0].IfceRef0177 != 0))
                _scene.IfceRef0178();
            if (_actionAssets != null && _scene.mainActionButton != null)
                _scene.mainActionButton.IfceRef0179(difficulty);
        }

        private static Il2CppReferenceArray<Material> Copy(Il2CppReferenceArray<Material> source)
        {
            var result = new Il2CppReferenceArray<Material>(source.Length);
            for (int i = 0; i < source.Length; i++) result[i] = source[i];
            return result;
        }

        private static Il2CppStructArray<T> Copy<T>(Il2CppStructArray<T> source) where T : unmanaged
        {
            var result = new Il2CppStructArray<T>(source.Length);
            for (int i = 0; i < source.Length; i++) result[i] = source[i];
            return result;
        }

        public void Dispose()
        {
            if (_restore.Count > 0 || _ratingLabels.Count > 0)
            {
                foreach (var restore in _restore)
                {
                    try { restore(); }
                    catch (Exception error) { Report(error); }
                }
                _restore.Clear();
                foreach (var label in _ratingLabels)
                {
                    try { label.RestoreFont(); }
                    catch (Exception error) { Report(error); }
                }
                _ratingLabels.Clear();
                try { Refresh(); }
                catch (Exception error) { Report(error); }
            }
            if (_actionAssets != null) Object.Destroy(_actionAssets);
            _actionAssets = null;
            foreach (var copy in _copies) copy.Dispose();
            _copies.Clear();
        }

        internal static void Report(Exception error) =>
            ChartExtMod.Log.Warning("[CustomSong] rehearsal difficulty appearance: " + error.Message);
    }
}
