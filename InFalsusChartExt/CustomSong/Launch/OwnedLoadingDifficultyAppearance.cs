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
#if LAYER_CANVAS
using TransitionLayer = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using TransitionLayer = Il2Cpp.SongTransitionLayer;
#endif
#elif BEPINEX
using ifapp.Game.UI.Common;
using Str;
using Family = FastText.Data.FastTextFontFamily;
using Text = FastText.FastText;
#if LAYER_CANVAS
using TransitionLayer = global::ifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using TransitionLayer = global::SongTransitionLayer;
#endif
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
        private static DifficultyFrameMaterials.ColorBinding _backgroundGlow;
        private static TitleColorBinding _titleForeground, _titleShadow;
        private static TransitionLayer _layer;
        private static bool _started;
        private readonly record struct LabelState(Text Text, Family OriginalFamily, Family Fallback,
            TextParameters Original, string Title);

        private readonly record struct TitleColorBinding(Constrained2D Node, Color Original, Color Published)
        {
            internal void Restore()
            {
                if (Node == null) return;
                var current = Node.IfceRef0011;
                if (current.r != Published.r || current.g != Published.g || current.b != Published.b) return;
                var restore = new Color(Original.r, Original.g, Original.b, current.a);
                Node.IfceRef0110(ref restore);
            }
        }

        internal static void Apply(TransitionLayer layer, DifficultyAppearance style, int slot)
#if LAYER_CANVAS
        { return; }
#else
        {
            if (layer == null || style == null) return;
            _layer = layer;
            _started = (int)layer.IfceRef0041 != 0;
            try
            {
                var elements = layer.difficultyElements;
                if (elements.DifficultyTextValue is { } labels)
                {
                    int language = CustomSongSchema.LanguageIndex((int)Strings.GetCurrentLocalization());
                    string title = style.ReadName(language, abbreviated: false);
                    for (int i = 0; i < labels.Length; i++)
                    {
                        var text = labels[i]?.IfceRef0048;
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
                {
                    ApplyTitleColor(ref _titleForeground, titleLayers[0], "DifficultyValue", rgb, shadow: false);
                    ApplyTitleColor(ref _titleShadow, titleLayers[1], "DifficultyValueShadow", rgb, shadow: true);
                }
            }
            catch (Exception error)
            {
                Clear();
                ChartExtMod.Log.Warning("[CustomSong] loading difficulty appearance: " + error.Message);
            }
        }
#endif

        private static void ApplyTitleColor(ref TitleColorBinding binding, Constrained2D node, string name,
            DifficultyTitleRgb theme, bool shadow)
        {
            if (node == null || node.gameObject.name != name || node.IfceRef0035 != Constrained2DType.FastText ||
                node.constrained2DTransform.disableColor) return;
            var original = node.IfceRef0011;
            var published = DifficultyFrameMaterials.ThemeTextColor(theme, original.a);
            if (shadow)
            {
                int peak = Math.Max(theme.Red, Math.Max(theme.Green, theme.Blue));
                float scale = peak == 0 ? 0f : Mathf.Max(original.r, Mathf.Max(original.g, original.b)) / peak;
                published = new Color(theme.Red * scale, theme.Green * scale, theme.Blue * scale, original.a);
            }
            binding = new TitleColorBinding(node, original, published);
            node.IfceRef0110(ref published);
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
            if (TransitionLayer.IfceRef0127 != _layer || (_started && (int)_layer.IfceRef0041 == 0))
                Clear();
            else if ((int)_layer.IfceRef0041 != 0)
                _started = true;
        }

        internal static void Clear()
        {
            _layer = null;
            _started = false;
            _backgroundGlow.Dispose();
            _backgroundGlow = default;
            RestoreTitleColor(ref _titleForeground);
            RestoreTitleColor(ref _titleShadow);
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

        private static void RestoreTitleColor(ref TitleColorBinding binding)
        {
            try { binding.Restore(); }
            catch (Exception error) { ChartExtMod.Log.Warning("[CustomSong] restoring loading title color: " + error.Message); }
            finally { binding = default; }
        }
    }
}
