using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Install;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game.UI.Common;
using Il2CppStr;
using Family = Il2CppFastText.Data.FastTextFontFamily;
using Text = Il2CppFastText.FastText;
using TransitionLayer = Il2Cpp.SongTransitionLayer;
#elif BEPINEX
using ifapp.Game.UI.Common;
using Str;
using Family = FastText.Data.FastTextFontFamily;
using Text = FastText.FastText;
using TransitionLayer = global::SongTransitionLayer;
#endif

namespace InFalsusChartExt
{
    // Applies the published custom chart's appearance to its prepared transition layer.
    internal static class OwnedLoadingDifficultyAppearance
    {
        // Per request: two 2048² jackets, one 2048x1024 stripe sheet, and five small sprites.
        private static readonly DifficultyFrameMaterials Materials = new(41 * 1024 * 1024, cacheSources: false);
        private static readonly List<DifficultyFrameMaterials.Binding> Frames = new();
        private static readonly List<LabelState> Labels = new();
        private static DifficultyFrameMaterials.ColorBinding _backgroundGlow, _titleShadow;
        private static TransitionLayer _layer;
        private static bool _started;
        private readonly record struct LabelState(Text Text, Family OriginalFamily, Family Fallback,
            TextParameters Original, string Title);

        internal static void Apply(TransitionLayer layer, DifficultyAppearance style, int slot)
        {
            if (layer == null || style == null) return;
            _layer = layer;
            _started = (int)layer._A != 0;
            try
            {
                var elements = layer.difficultyElements;
                if (elements.DifficultyTextValue is { } labels)
                {
                    int language = CustomSongSchema.LanguageIndex((int)Strings.GetCurrentLocalization());
                    string title = style.ReadName(language, abbreviated: false);
                    for (int i = 0; i < labels.Length; i++)
                    {
                        var text = labels[i]?._i;
                        if (title == null || text == null) continue;
                        var fallback = SongTitleFontFallback.SelectForText(text, title);
                        Labels.Add(new LabelState(text, text.FontFamilyAsset, fallback, text.textParameters, title));
                        if (fallback != null) text.SetFontFamilyAsset(fallback);
                        var display = TextParameters.CreateDirectString(title);
                        text.SetText(ref display);
                    }
                }
                if (style.TitleColor is not DifficultyTitleRgb rgb) return;
                Tint(elements.Bg, elements.DifficultyToBg, slot, rgb, "BG");
                Tint(elements.Screen, elements.DifficultyToScreen, slot, rgb, "Screen");
                Tint(elements.LevelBg, elements.DifficultyToLevelBg, slot, rgb, "LevelBG");
                Tint(elements.Seperator, elements.DifficultyToSeperator, slot, rgb, "Seperator");
                Tint(elements.Box, elements.DifficultyToBox, slot, rgb, "VenetianBlindBox");
                Tint(elements.JacketBg, elements.DifficultyToJacketBg, slot, rgb, "JacketBG", neutral: false);
                Tint(elements.JacketFrame, elements.DifficultyToJacketFrame, slot, rgb, "JacketFrame");
                Tint(elements.BackgroundLines, elements.DifficultyToBackgroundLines, slot, rgb, "bg-linedetails");
                _backgroundGlow = DifficultyFrameMaterials.TintColor(elements.BackgroundGlow, rgb, keepBrightness: true);
                var titleLayers = elements.DifficultyTextValue;
                if (titleLayers != null && titleLayers.Length == 2)
                    _titleShadow = DifficultyFrameMaterials.TintLoadingTitleShadow(titleLayers[1], rgb);
            }
            catch (Exception error)
            {
                Clear();
                ChartExtMod.Log.Warning("[CustomSong] loading difficulty appearance: " + error.Message);
            }
        }

        private static void Tint(Constrained2D node, Il2CppReferenceArray<Material> originals,
            int slot, DifficultyTitleRgb rgb, string layerName, bool neutral = true)
        {
            if (originals == null || (uint)slot >= originals.Length) return;
            var original = originals[slot];
            if (original == null || original.name != $"SongTransition-Difficulty{slot}-{layerName}") return;
            var binding = Materials.BindLayer(node, original, slot, rgb, neutral);
            if (binding != null) Frames.Add(binding);
        }

        internal static void Tick()
        {
            if (_layer == null) return;
            if (TransitionLayer._zB != _layer || (_started && (int)_layer._A == 0))
                Clear();
            else if ((int)_layer._A != 0)
                _started = true;
        }

        internal static void Clear()
        {
            _layer = null;
            _started = false;
            _backgroundGlow.Dispose();
            _titleShadow.Dispose();
            _backgroundGlow = _titleShadow = default;
            foreach (var frame in Frames) frame.Dispose();
            Frames.Clear();
            Materials.ClearSources();
            foreach (var label in Labels)
            {
                try
                {
                    var text = label.Text;
                    if (text == null) continue;
                    if (label.Fallback != null && text.FontFamilyAsset == label.Fallback)
                        text.SetFontFamilyAsset(label.OriginalFamily);
                    var current = text.textParameters;
                    if (current.Key == Strings.Key.NONE && current.Layout == TextParameters.ParameterLayout.DirectString &&
                        current.Param0_String == label.Title)
                    {
                        var original = label.Original;
                        text.SetText(ref original);
                    }
                }
                catch (Exception error) { ChartExtMod.Log.Warning("[CustomSong] restoring loading title: " + error.Message); }
            }
            Labels.Clear();
        }
    }
}
