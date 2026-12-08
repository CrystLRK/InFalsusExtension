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
using TransitionLayer = Il2Cpp.SongTransitionLayer;
#elif BEPINEX
using ifapp.Game.UI.Common;
using Str;
using Family = FastText.Data.FastTextFontFamily;
using TransitionLayer = global::SongTransitionLayer;
#endif

namespace InFalsusChartExt
{
    // Applies the published custom chart's appearance to its prepared transition layer.
    internal static class OwnedLoadingDifficultyAppearance
    {
        private static readonly DifficultyFrameMaterials Materials = new();
        private static readonly List<DifficultyFrameMaterials.Binding> Frames = new();
        private static readonly List<LabelState> Labels = new();
        private static TransitionLayer _layer;
        private static bool _started;
        private readonly record struct LabelState(Constrained2D Node, Family Family, Family Fallback, Color Color, Color? Tint);

        internal static void Apply(TransitionLayer layer, DifficultyAppearance style, int slot)
        {
            if (layer == null || style == null) return;
            _layer = layer;
            _started = (int)layer._A != 0;
            try
            {
                var elements = layer.difficultyElements;
                int language = CustomSongSchema.LanguageIndex((int)Strings.GetCurrentLocalization());
                string title = style.ReadName(language, abbreviated: false);
                var labels = elements.DifficultyTextValue;
                if (labels != null)
                {
                    for (int i = 0; i < labels.Length; i++)
                    {
                        var label = labels[i];
                        if (label?._i == null) continue;
                        var originalFamily = label._i.FontFamilyAsset;
                        var fallback = SongTitleFontFallback.SelectForText(label._i, title);
                        Color original = label._E;
                        Color? color = null;
                        if (style.TitleColor is DifficultyTitleRgb tint)
                        {
                            float brightness = Mathf.Max(original.r, Mathf.Max(original.g, original.b));
                            color = new Color(tint.Red * brightness / 255f, tint.Green * brightness / 255f,
                                tint.Blue * brightness / 255f);
                        }
                        Labels.Add(new LabelState(label, originalFamily, fallback, original, color));
                        if (title != null)
                        {
                            if (fallback != null) label._i.SetFontFamilyAsset(fallback);
                            label._i.SetTextNonLocalized(title);
                        }
                        if (color is Color painted) label._grA(painted.r, painted.g, painted.b);
                    }
                }
                if (style.TitleColor is not DifficultyTitleRgb rgb) return;
                Tint(elements.LevelBg, elements.DifficultyToLevelBg, slot, rgb);
                Tint(elements.Seperator, elements.DifficultyToSeperator, slot, rgb);
                Tint(elements.Box, elements.DifficultyToBox, slot, rgb);
                Tint(elements.JacketFrame, elements.DifficultyToJacketFrame, slot, rgb);
            }
            catch (Exception error)
            {
                Clear();
                ChartExtMod.Log.Warning("[CustomSong] loading difficulty appearance: " + error.Message);
            }
        }

        private static void Tint(Constrained2D node, Il2CppReferenceArray<Material> originals,
            int slot, DifficultyTitleRgb rgb)
        {
            if (originals == null || (uint)slot >= originals.Length) return;
            var binding = Materials.BindLayer(node, originals[slot], slot, rgb, neutral: true);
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
            foreach (var label in Labels)
            {
                if (label.Node == null) continue;
                if (label.Fallback != null && label.Node._i != null && label.Node._i.FontFamilyAsset == label.Fallback)
                    label.Node._i.SetFontFamilyAsset(label.Family);
                Color current = label.Node._E;
                if (label.Tint is Color tint && current.r == tint.r && current.g == tint.g && current.b == tint.b)
                    label.Node._grA(label.Color.r, label.Color.g, label.Color.b);
            }
            Labels.Clear();
            foreach (var frame in Frames) frame.Dispose();
            Frames.Clear();
            Materials.ClearSources();
        }
    }
}
