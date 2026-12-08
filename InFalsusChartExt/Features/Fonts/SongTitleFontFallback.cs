using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HarmonyLib;
using InFalsusChartExt.CustomSong.Lifecycle;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppStr;
using UnityEngine;
using Asset = Il2CppFastText.Data.FastTextAsset;
using Family = Il2CppFastText.Data.FastTextFontFamily;
using Selection = Il2Cpp_K._SH;
using Style = Il2CppFastText.FastText.FastTextStyle;
using TitleText = Il2CppFastText.FastText;
using Il2Cppifapp.Game.Scenes.SongSelect;

namespace InFalsusChartExt
{
    internal static class SongTitleFontFallback
    {
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";
        private const string FontResource = "IFCE.SongTitle.SourceHanSansSC.otf";
        private const int FaceCount = 6;
        private const int SourceLimit = 32;
        private const int FamilyLimit = 8;

        private static readonly Dictionary<int, HashSet<uint>> OriginalCoverage = new();
        private static readonly Dictionary<(int Settings, int Behaviours, float Multiplier), Family> PrivateFamilies = new();
        private static Il2CppStructArray<byte> _fallbackBytes;
        private static HashSet<uint> _fallbackCoverage;
        private static bool _fontRead;
        private static bool _reportedError;

        private static bool Enabled()
        {
            var build = BuildProfile.Current;
            return BuildProfile.Supports(NativeCapability.CustomSong) &&
                string.Equals(build.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(build.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryResolveTitle(Selection selection, out string title, out Strings.Localization locale)
        {
            title = null;
            locale = default;
            if (selection == null || !CustomSongRuntime.TryGetSongByRuntimeId(selection._A.Value, out _))
                return false;

            // Both native cards pass this DynamicString to FastText. TextParameters uses
            // key zero for that overload, also when the dynamic provider supplies the title.
            title = Strings.GetDynamic(DynamicStringTypeFlags.SongTitle, selection._A).CreateString();
            Strings.Get(default(Strings.Key), out locale);
            return !string.IsNullOrEmpty(title);
        }

        private static Family SelectFamily(Family original, Style style, string title, Strings.Localization locale)
        {
            if (original == null) return null;
            var set = original.GetFontSet(locale);
            var assets = set?.FontAssets;
            int slot = (int)style;
            if (assets == null || slot >= assets.Length) return null;
            Asset primary = assets[slot] ?? assets[0];
            if (primary == null) return null;

            int id = primary.GetInstanceID();
            if (!OriginalCoverage.TryGetValue(id, out var coverage))
            {
                if (OriginalCoverage.Count >= SourceLimit) return null;
                var raw = primary.RawBytes;
                if (raw == null || raw.Length == 0) return null;
                byte[] bytes = new byte[raw.Length];
                for (int i = 0; i < bytes.Length; i++)
                    bytes[i] = raw[i];
                coverage = SongTitleFontCoverage.Read(bytes);
                OriginalCoverage.Add(id, coverage);
            }

            // A FastText family presents a single shaping face. Use this path only
            // where the native face would supply no visible characters.
            if (coverage == null || !ContainsOnlyMissingGlyphs(title, coverage))
                return null;

            ReadFallback();
            if (_fallbackCoverage == null || !HasCoverage(title, _fallbackCoverage))
                return null;

            var settings = original.settings;
            float multiplier = primary.PointSizeMultiplier;
            if (settings == null || !float.IsFinite(multiplier) || multiplier <= 0f)
                return null;
            var key = (settings.GetInstanceID(), (int)original.behaviours, multiplier);
            if (PrivateFamilies.TryGetValue(key, out Family result)) return result;
            if (PrivateFamilies.Count >= FamilyLimit) return null;

            var fallback = ScriptableObject.CreateInstance<Asset>();
            fallback.Identifier = "IFCE.SongTitle.SourceHanSansSC";
            fallback.RawBytes = _fallbackBytes;
            fallback.PointSizeMultiplier = multiplier;
            var faces = new Il2CppReferenceArray<Asset>(FaceCount);
            for (int i = 0; i < faces.Length; i++)
                faces[i] = fallback;

            result = ScriptableObject.CreateInstance<Family>();
            result.settings = settings;
            result.behaviours = original.behaviours;
            result.supportsLocalization = false;
            result.fontAssets = faces;
            result.EnsureLookups();
            PrivateFamilies.Add(key, result);
            return result;
        }

        private static bool ContainsOnlyMissingGlyphs(string title, HashSet<uint> coverage)
        {
            bool missing = false;
            foreach (Rune rune in title.EnumerateRunes())
            {
                if (Rune.IsWhiteSpace(rune)) continue;
                UnicodeCategory category = Rune.GetUnicodeCategory(rune);
                if (category is UnicodeCategory.OtherNotAssigned or UnicodeCategory.Control or
                    UnicodeCategory.Format or UnicodeCategory.NonSpacingMark or
                    UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark ||
                    rune.Value == Rune.ReplacementChar.Value || coverage.Contains((uint)rune.Value))
                    return false;
                missing = true;
            }
            return missing;
        }

        private static bool HasCoverage(string title, HashSet<uint> coverage)
        {
            foreach (Rune rune in title.EnumerateRunes())
                if (!Rune.IsWhiteSpace(rune) && !coverage.Contains((uint)rune.Value))
                    return false;
            return true;
        }

        private static void ReadFallback()
        {
            if (_fontRead) return;
            _fontRead = true;
            using Stream resource = typeof(SongTitleFontFallback).Assembly.GetManifestResourceStream(FontResource);
            if (resource == null) return;
            using var buffer = new MemoryStream((int)resource.Length);
            resource.CopyTo(buffer);
            byte[] font = buffer.ToArray();
            _fallbackCoverage = SongTitleFontCoverage.Read(font);
            if (_fallbackCoverage != null)
                _fallbackBytes = new Il2CppStructArray<byte>(font);
        }

        private static (Family Default, Family Alternate, Family DefaultFallback, Family AlternateFallback)
            Plan(Selection selection, Family normal, Family alternate, TitleText text)
        {
            if (text == null || !TryResolveTitle(selection, out string title, out var locale))
                return default;
            return (normal, alternate, SelectFamily(normal, text.Style, title, locale),
                SelectFamily(alternate, text.Style, title, locale));
        }

        private static void Report(Exception error)
        {
            if (_reportedError) return;
            _reportedError = true;
            ChartExtMod.Log.Warning("[ChartExt] song title fallback: " + error.GetType().Name);
        }

        [HarmonyPatch(typeof(LargeSongCard), "_OS")]
        private static class LargeCard
        {
            [HarmonyPrepare]
            private static bool Prepare() => Enabled();

            [HarmonyPrefix]
            private static void Prefix(LargeSongCard __instance, ref Selection __0,
                out (Family Default, Family Alternate, Family DefaultFallback, Family AlternateFallback) __state)
            {
                __state = default;
                try
                {
                    if (__instance == null || __0 == null) return;
                    var titles = __instance.songNames;
                    if (titles == null || titles.Length != 2 || titles[0] == null || titles[1] == null ||
                        titles[0].Style != titles[1].Style)
                        return;
                    __state = Plan(__0, __instance.defaultSongFontFamily,
                        __instance.tokonagiFontFamily, titles[0]);
                    if (__state.DefaultFallback != null)
                        __instance.defaultSongFontFamily = __state.DefaultFallback;
                    if (__state.AlternateFallback != null)
                        __instance.tokonagiFontFamily = __state.AlternateFallback;
                }
                catch (Exception error) { Report(error); }
            }

            [HarmonyFinalizer]
            private static void Restore(LargeSongCard __instance,
                (Family Default, Family Alternate, Family DefaultFallback, Family AlternateFallback) __state)
            {
                try
                {
                    if (__instance == null) return;
                    if (__state.DefaultFallback != null && __instance.defaultSongFontFamily == __state.DefaultFallback)
                        __instance.defaultSongFontFamily = __state.Default;
                    if (__state.AlternateFallback != null && __instance.tokonagiFontFamily == __state.AlternateFallback)
                        __instance.tokonagiFontFamily = __state.Alternate;
                }
                catch (Exception error) { Report(error); }
            }
        }

        [HarmonyPatch(typeof(SmallSongCard), "_tS")]
        private static class SmallCard
        {
            [HarmonyPrepare]
            private static bool Prepare() => Enabled();

            [HarmonyPrefix]
            private static void Prefix(SmallSongCard __instance, Selection __1,
                out (Family Default, Family Alternate, Family DefaultFallback, Family AlternateFallback) __state)
            {
                __state = default;
                try
                {
                    if (__instance == null || __1 == null) return;
                    __state = Plan(__1, __instance.defaultSongFontFamily,
                        __instance.tokonagiFontFamily, __instance.songName);
                    if (__state.DefaultFallback != null)
                        __instance.defaultSongFontFamily = __state.DefaultFallback;
                    if (__state.AlternateFallback != null)
                        __instance.tokonagiFontFamily = __state.AlternateFallback;
                }
                catch (Exception error) { Report(error); }
            }

            [HarmonyFinalizer]
            private static void Restore(SmallSongCard __instance,
                (Family Default, Family Alternate, Family DefaultFallback, Family AlternateFallback) __state)
            {
                try
                {
                    if (__instance == null) return;
                    if (__state.DefaultFallback != null && __instance.defaultSongFontFamily == __state.DefaultFallback)
                        __instance.defaultSongFontFamily = __state.Default;
                    if (__state.AlternateFallback != null && __instance.tokonagiFontFamily == __state.AlternateFallback)
                        __instance.tokonagiFontFamily = __state.Alternate;
                }
                catch (Exception error) { Report(error); }
            }
        }
    }
}
