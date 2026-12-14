#if BEPINEX
extern alias GameData;
#endif
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HarmonyLib;
using InFalsusChartExt.CustomSong.Lifecycle;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
#if MELONLOADER
using Il2CppStr;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.Game.UI;
using Il2Cppifapp.Game.UI.Common;
using TransitionLayer = Il2Cpp.SongTransitionLayer;
using Asset = Il2CppFastText.Data.FastTextAsset;
using Family = Il2CppFastText.Data.FastTextFontFamily;
using Selection = Il2Cpp_K._SH;
using Style = Il2CppFastText.FastText.FastTextStyle;
using TitleText = Il2CppFastText.FastText;
using PackCard = Il2Cppifapp.Game.PackSongCardMember;
using Il2Cppifapp.Game.Scenes.SongSelect;
#elif BEPINEX
using Str;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.Game.UI;
using ifapp.Game.UI.Common;
using TransitionLayer = global::SongTransitionLayer;
using Asset = FastText.Data.FastTextAsset;
using Family = FastText.Data.FastTextFontFamily;
using Selection = GameData::_K._SH;
using Style = FastText.FastText.FastTextStyle;
using TitleText = FastText.FastText;
using PackCard = ifapp.Game.PackSongCardMember;
using ifapp.Game.Scenes.SongSelect;
#endif

namespace InFalsusChartExt
{
    internal static class SongTitleFontFallback
    {
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";
        private const string FallbackFile = "font.otf";
        private const int FaceCount = 6;
        private const int SourceLimit = 32;
        private const int FamilyLimit = 8;

        private static readonly Dictionary<int, HashSet<uint>> OriginalCoverage = new();
        private static readonly Dictionary<(int Settings, int Behaviours, float Multiplier), Family> PrivateFamilies = new();
        private static Il2CppStructArray<byte> _fallbackBytes;
        private static HashSet<uint> _fallbackCoverage;
        private static bool _fontRead;
        private static bool _reportedError;

        // Song cards reset the title family themselves, but only set the artist text.
        private readonly record struct ArtistBinding(TitleText Owner, int Instance, Family Original, Family Applied);
        private static readonly Dictionary<IntPtr, ArtistBinding> Artists = new();

        internal static Family ArtistSource(TitleText text)
        {
            var current = text.fontFamilyAsset;
            return Artists.TryGetValue(text.Pointer, out var binding) &&
                current == binding.Applied && binding.Owner != null && binding.Instance == text.GetInstanceID()
                ? binding.Original : current;
        }

        private static void RestoreArtist(IntPtr key)
        {
            if (!Artists.Remove(key, out var binding)) return;
            var text = binding.Owner;
            if (text != null && text.Pointer == key && text.GetInstanceID() == binding.Instance &&
                text.fontFamilyAsset == binding.Applied && binding.Original != null)
                text.SetFontFamilyAsset(binding.Original);
        }

        internal static void ClearArtists(bool keepLoaded)
        {
            if (!keepLoaded) _artistLayer = null;
            if (Artists.Count == 0) return;
            foreach (var key in new List<IntPtr>(Artists.Keys))
            {
                try
                {
                    var text = Artists[key].Owner;
                    if (keepLoaded && text != null && text.gameObject.scene.isLoaded) continue;
                    RestoreArtist(key);
                }
                catch (Exception error) { Artists.Remove(key); Report(error); }
            }
        }

        private static string ResolveArtist(Selection selection)
        {
            try
            {
                if (selection == null || !Enabled()) return null;
                return ResolveArtist(selection._A);
            }
            catch (Exception error) { Report(error); return null; }
        }

        private static string ResolveArtist(SongId song)
        {
            try
            {
                return Enabled() && CustomSongRuntime.TryGetSongByRuntimeId(song.Value, out _)
                    ? Strings.GetDynamic(DynamicStringTypeFlags.SongArtist, song).CreateString() : null;
            }
            catch (Exception error) { Report(error); return null; }
        }

        private static void BindArtist(TitleText text, string artist, bool published = false)
        {
            if (text == null) return;
            var key = text.Pointer;
            try
            {
                if (string.IsNullOrEmpty(artist))
                {
                    RestoreArtist(key);
                    return;
                }
                if (published && !DisplaysTitle(text, artist)) return;
                var original = ArtistSource(text);
                Strings.Get(default(Strings.Key), out var locale);
                if (published) locale = text.targetLocalization;
                var fallback = SelectFamily(original, text.Style, artist, locale);
                if (fallback == null)
                {
                    RestoreArtist(key);
                    return;
                }
                if (Artists.Count >= 1024 && !Artists.ContainsKey(key)) return;
                if (text.fontFamilyAsset != fallback)
                {
                    Artists[key] = new ArtistBinding(text, text.GetInstanceID(), original, fallback);
                    text.SetFontFamilyAsset(fallback);
                }
                // An already shaped label must also lay out its existing text again.
                if (published)
                {
                    var parameters = text.textParameters;
                    text.SetText(ref parameters);
                }
            }
            catch (Exception error)
            {
                RestoreArtist(key);
                Report(error);
            }
        }

        private static void BindArtists(Il2CppReferenceArray<Constrained2D> nodes, string artist, bool published)
        {
            if (nodes == null) return;
            for (int i = 0; i < nodes.Length; ++i)
                BindArtist(nodes[i]?._i, artist, published);
        }

        private static void BindArtists(Il2CppReferenceArray<TitleText> nodes, SongId song)
        {
            if (nodes == null) return;
            var artist = ResolveArtist(song);
            for (int i = 0; i < nodes.Length; ++i)
                BindArtist(nodes[i], artist);
        }

        internal static void BindPackArtist(PackCard card, Selection selection, bool published = false)
        {
            try { BindArtists(card?.artistNameTexts, ResolveArtist(selection), published); }
            catch (Exception error) { Report(error); }
        }

        // The loading banner outlives an individual chart. Release only our own
        // labels once the transition returns to idle, even on a cancelled load.
        private static TransitionLayer _artistLayer;
        internal static void TickLoadingArtist()
        {
            var owner = _artistLayer;
            if (ReferenceEquals(owner, null)) return;
            try
            {
                if (owner != null && owner == TransitionLayer._zB && (int)owner._A != 0) return;
                _artistLayer = null;
                if (owner != null) BindArtists(owner.artist, null, false);
            }
            catch (Exception error) { _artistLayer = null; Report(error); }
        }

        private static bool Enabled()
        {
            var build = BuildProfile.Current;
            return BuildProfile.Supports(NativeCapability.CustomSong) &&
                string.Equals(build.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(build.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryResolveTitle(Selection selection, out string title, out Strings.Localization locale)
        {
            if (selection != null) return TryResolveTitle(selection._A, out title, out locale);
            title = null;
            locale = default;
            return false;
        }

        private static bool TryResolveTitle(SongId song, out string title, out Strings.Localization locale)
        {
            title = null;
            locale = default;
            if (!CustomSongRuntime.TryGetSongByRuntimeId(song.Value, out _)) return false;
            title = Strings.GetDynamic(DynamicStringTypeFlags.SongTitle, song).CreateString();
            Strings.Get(default(Strings.Key), out locale);
            return !string.IsNullOrEmpty(title);
        }

        internal static Family SelectForText(TitleText text, string content)
        {
            if (text == null || string.IsNullOrEmpty(content) || !Enabled()) return null;
            Strings.Get(default(Strings.Key), out var locale);
            return SelectFamily(text.FontFamilyAsset, text.Style, content, locale);
        }

        // Resolve the face the level label will use, before changing the live label.
        internal static Family SelectForLevel(Family source, Style style, string content, Strings.Localization locale)
            => Enabled() ? SelectFamily(source, style, content, locale) : null;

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

            // FastText shapes this title with one face. As in CustomSong, try the
            // fallback when the native face cannot cover the title. Require full
            // coverage before letting the target card use the alternate face.
            if (coverage == null || CoversTitle(title, coverage))
                return null;

            ReadFallback();
            if (_fallbackCoverage == null || !CoversTitle(title, _fallbackCoverage))
                return null;

            var settings = original.settings;
            float multiplier = primary.PointSizeMultiplier;
            if (settings == null || !float.IsFinite(multiplier) || multiplier <= 0f)
                return null;
            var key = (settings.GetInstanceID(), (int)original.behaviours, multiplier);
            if (PrivateFamilies.TryGetValue(key, out Family result)) return result;
            if (PrivateFamilies.Count >= FamilyLimit) return null;

            var fallback = ScriptableObject.CreateInstance<Asset>();
            fallback.Identifier = "IFCE.SongTitle.ExternalFallback";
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

        private static bool CoversTitle(string title, HashSet<uint> coverage)
        {
            foreach (Rune rune in title.EnumerateRunes())
            {
                if (Rune.IsWhiteSpace(rune) ||
                    Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format ||
                    rune.Value is (>= 0xFE00 and <= 0xFE0F) or (>= 0xE0100 and <= 0xE01EF))
                    continue;

                if (!coverage.Contains((uint)rune.Value))
                    return false;
            }
            return true;
        }

        private static void ReadFallback()
        {
            if (_fontRead) return;
            _fontRead = true;
            try
            {
                string path = Path.Combine(PluginEnvironment.SharedDataDirectory, "resources", "fonts", FallbackFile);
                byte[] font = ReadFontFile(path);
                var coverage = SongTitleFontCoverage.Read(font);
                if (coverage == null) throw new InvalidDataException("No usable glyphs");
                // Publish only after the native byte array has also been created.
                _fallbackBytes = new Il2CppStructArray<byte>(font);
                _fallbackCoverage = coverage;
            }
            catch (Exception error)
            {
                ChartExtMod.Log?.Warning("[ChartExt] resources/fonts/font.otf unavailable (" +
                    error.GetType().Name + "). Keeping original fonts until restart.");
            }
        }

        private static byte[] ReadFontFile(string path)
        {
            // Check the font's own OpenType checksum, not a hash of the packaged face.
            using var file = File.OpenRead(path);
            if (file.Length < 28 || file.Length > Array.MaxLength)
                throw new InvalidDataException("Invalid font length");
            using var reader = new BinaryReader(file);
            byte[] header = reader.ReadBytes(12);
            uint signature = BinaryPrimitives.ReadUInt32BigEndian(header);
            int tables = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(4));
            if ((signature != 0x4F54544F && signature != 0x00010000) ||
                tables == 0 || 12 + tables * 16 > file.Length)
                throw new InvalidDataException("Invalid OpenType directory");
            file.Position = 0;
            byte[] font = reader.ReadBytes((int)file.Length);
            if (font.Length != file.Length) throw new EndOfStreamException();
            for (int i = 12; i < 12 + tables * 16; i += 16)
            {
                uint offset = BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(i + 8));
                uint size = BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(i + 12));
                if ((long)offset + size > font.Length)
                    throw new InvalidDataException("Truncated OpenType table");
            }
            uint sum = 0;
            int pos = 0;
            for (; pos <= font.Length - 4; pos += 4)
                sum = unchecked(sum + BinaryPrimitives.ReadUInt32BigEndian(font.AsSpan(pos)));
            for (int shift = 24; pos < font.Length; pos++, shift -= 8)
                sum = unchecked(sum + ((uint)font[pos] << shift));
            if (sum != 0xB1B0AFBA) throw new InvalidDataException("Invalid OpenType checksum");
            return font;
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

        internal sealed class TitleFamilies : IDisposable
        {
            private readonly Family _normal, _alternate, _normalFallback, _alternateFallback;
            private readonly Action<Family> _setNormal, _setAlternate;

            private TitleFamilies(Family normal, Family alternate, Family normalFallback,
                Family alternateFallback, Action<Family> setNormal, Action<Family> setAlternate)
            {
                _normal = normal;
                _alternate = alternate;
                _normalFallback = normalFallback;
                _alternateFallback = alternateFallback;
                _setNormal = setNormal;
                _setAlternate = setAlternate;
            }

            internal static TitleFamilies Begin(SongId song, Il2CppReferenceArray<Constrained2D> titles,
                Family normal, Family alternate, Action<Family> setNormal, Action<Family> setAlternate)
            {
                if (titles == null || titles.Length == 0 || titles[0]?._i == null) return null;
                var style = titles[0]._i.Style;
                for (int i = 1; i < titles.Length; i++)
                    if (titles[i]?._i == null || titles[i]._i.Style != style) return null;
                return Begin(song, style, normal, alternate, setNormal, setAlternate);
            }

            internal static TitleFamilies Begin(SongId song, Style style, Family normal, Family alternate,
                Action<Family> setNormal, Action<Family> setAlternate)
            {
                TitleFamilies binding = null;
                try
                {
                    if (!TryResolveTitle(song, out string content, out var locale)) return null;
                    var normalFallback = SelectFamily(normal, style, content, locale);
                    var alternateFallback = SelectFamily(alternate, style, content, locale);
                    if (normalFallback == null && alternateFallback == null) return null;
                    binding = new TitleFamilies(normal, alternate, normalFallback, alternateFallback, setNormal, setAlternate);
                    if (normalFallback != null) setNormal(normalFallback);
                    if (alternateFallback != null) setAlternate(alternateFallback);
                    return binding;
                }
                catch (Exception error)
                {
                    binding?.Dispose();
                    Report(error);
                    return null;
                }
            }

            public void Dispose()
            {
                try
                {
                    if (_normalFallback != null) _setNormal(_normal);
                    if (_alternateFallback != null) _setAlternate(_alternate);
                }
                catch (Exception error) { Report(error); }
            }
        }

        internal static TitleFamilies PrepareLoadingTitle(TransitionLayer layer, SongId song)
        {
            try
            {
                if (_artistLayer != null && _artistLayer != layer)
                    BindArtists(_artistLayer.artist, null, false);
                _artistLayer = layer;
                BindArtists(layer.artist, ResolveArtist(song), false);
            }
            catch (Exception error) { Report(error); }
            return TitleFamilies.Begin(song, layer.songTitle, layer.defaultSongFontFamily, layer.tokonagiFontFamily,
                family => layer.defaultSongFontFamily = family, family => layer.tokonagiFontFamily = family);
        }

        internal static TitleFamilies PrepareGameplayTitle(GameScene scene, SongId song)
        {
            try
            {
                var hud = scene?.songInfoContainer;
                if (hud == null || !Enabled()) return null;
                try { BindArtists(hud.songArtist, song); }
                catch (Exception error) { Report(error); }
                return TitleFamilies.Begin(song, hud.songTitle, hud.defaultSongFontFamily,
                    hud.tokonagiFontFamily, family => hud.defaultSongFontFamily = family,
                    family => hud.tokonagiFontFamily = family);
            }
            catch (Exception error) { Report(error); return null; }
        }

        internal static TitleFamilies PrepareRehearsalTitle(StorySongTransitionScene scene, SongId song)
        {
            try { BindArtists(scene.artistText, ResolveArtist(song), false); }
            catch (Exception error) { Report(error); }
            return TitleFamilies.Begin(song, scene.songTitle, scene.defaultSongFontFamily, scene.tokonagiFontFamily,
                family => { if (scene != null) scene.defaultSongFontFamily = family; },
                family => { if (scene != null) scene.tokonagiFontFamily = family; });
        }

        internal static TitleFamilies ApplyReadyRehearsalTitle(StorySongTransitionScene scene, SongId song)
        {
            try { BindArtists(scene.artistText, ResolveArtist(song), true); }
            catch (Exception error) { Report(error); }
            var nodes = scene.songTitle;
            if (nodes == null || nodes.Length != 2 || !TryResolveTitle(song, out var content, out _)) return null;
            var title = nodes[0]?._i;
            var shadow = nodes[1]?._i;
            if (title == null || shadow == null || title == shadow ||
                title.FontFamilyAsset != shadow.FontFamilyAsset ||
                !DisplaysTitle(title, content) || !DisplaysTitle(shadow, content))
                return null;
            return TitleFamilies.Begin(song, nodes, title.FontFamilyAsset, null, family =>
            {
                ApplyTitleFamily(title, family);
                ApplyTitleFamily(shadow, family);
            }, null);
        }

        private static bool DisplaysTitle(TitleText text, string title)
        {
            var parameters = text.textParameters;
            return parameters.Layout switch
            {
                TextParameters.ParameterLayout.DynamicString => parameters.Param0_RuntimeDynamicString.CreateString() == title,
                TextParameters.ParameterLayout.DirectString => parameters.Param0_String == title,
                _ => false,
            };
        }

        private static void ApplyTitleFamily(TitleText text, Family family)
        {
            if (text == null) return;
            var originalText = text.textParameters;
            text.SetFontFamilyAsset(family);
            text.SetText(ref originalText);
        }

        [HarmonyPatch(typeof(ResultsScene), "Start")]
        private static class ResultsTitle
        {
            [HarmonyPrepare]
            private static bool Prepare() => Enabled();

            [HarmonyPrefix]
            private static void Prefix(ResultsScene __instance, out TitleFamilies __state)
            {
                __state = null;
                if (__instance == null) return;
                var payload = ResultsScene._Mq;
                if (payload == null || !CustomSongRuntime.TryGetSongByRuntimeId(payload._LYA.Id.Value, out _)) return;
                try { BindArtists(__instance.textMapping?.Artist, payload._LYA.Id); }
                catch (Exception error) { Report(error); }
                var titles = __instance.textMapping?.SongTitle;
                if (titles == null || titles.Length == 0 || titles[0] == null) return;
                var style = titles[0].Style;
                for (int i = 1; i < titles.Length; i++)
                    if (titles[i] == null || titles[i].Style != style) return;
                __state = TitleFamilies.Begin(payload._LYA.Id, style, __instance.defaultSongFontFamily,
                    __instance.tokonagiFontFamily, family => __instance.defaultSongFontFamily = family,
                    family => __instance.tokonagiFontFamily = family);
            }

            [HarmonyFinalizer]
            private static void Restore(TitleFamilies __state) => __state?.Dispose();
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
                    var texts = __instance?.artistNames;
                    if (texts != null)
                    {
                        string artist = ResolveArtist(__0);
                        for (int i = 0; i < texts.Length; ++i) BindArtist(texts[i], artist);
                    }
                }
                catch (Exception error) { Report(error); }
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
                try { BindArtist(__instance?.artistName, ResolveArtist(__1)); }
                catch (Exception error) { Report(error); }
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
