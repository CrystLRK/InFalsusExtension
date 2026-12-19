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
#if LAYER_CANVAS
using TransitionLayer = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using TransitionLayer = Il2Cpp.SongTransitionLayer;
#endif
using Asset = Il2CppFastText.Data.FastTextAsset;
using Family = Il2CppFastText.Data.FastTextFontFamily;
using Selection = IfceRef0012.IfceRef0259;
using Style = Il2CppFastText.FastText.FastTextStyle;
using TitleText = Il2CppFastText.FastText;
using PackCard = Il2Cppifapp.Game.PackSongCardMember;
using LargePack = Il2Cppifapp.Game.PackVisualMemberLarge;
using SmallPack = Il2Cppifapp.Game.PackVisualMemberSmall;
using PackData = IfceRef0012.IfceRef0260;
using Il2Cppifapp.Game.Scenes.SongSelect;
#elif BEPINEX
using Str;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.Game.UI;
using ifapp.Game.UI.Common;
#if LAYER_CANVAS
using TransitionLayer = global::ifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using TransitionLayer = global::SongTransitionLayer;
#endif
using Asset = FastText.Data.FastTextAsset;
using Family = FastText.Data.FastTextFontFamily;
using Selection = GameData::IfceRef0013.IfceRef0259;
using Style = FastText.FastText.FastTextStyle;
using TitleText = FastText.FastText;
using PackCard = ifapp.Game.PackSongCardMember;
using LargePack = ifapp.Game.PackVisualMemberLarge;
using SmallPack = ifapp.Game.PackVisualMemberSmall;
using PackData = GameData::IfceRef0013.IfceRef0260;
using ifapp.Game.Scenes.SongSelect;
#endif

namespace InFalsusChartExt
{
    internal static partial class SongTitleFontFallback
    {
        private const string FallbackFile = "font.otf";
        private const int FaceCount = 6;
        private const int SourceLimit = 32;
        private const int FamilyLimit = 8;

        private static readonly Dictionary<int, HashSet<uint>> OriginalCoverage = new();
        private static readonly Dictionary<(int Settings, int Behaviours, float Multiplier, int Face), Family> PrivateFamilies = new();
        private static Il2CppStructArray<byte> _fallbackBytes;
        private static HashSet<uint> _fallbackCoverage;
        private static bool _fontRead;
        private static bool _reportedError;

        // Prepared once on the loader thread. No font directory search on UI updates.
        private sealed class LocalFace
        {
            internal readonly string FileName;
            internal HashSet<uint> Coverage;
            internal byte[] Bytes;
            internal Il2CppStructArray<byte> Shared;
            internal LocalFace(string fileName) => FileName = fileName;
        }
        private static readonly LocalFace[] LocalFaces =
            { new("segoeui.ttf"), new("seguisym.ttf"), new("tahoma.ttf") };
        private static readonly int[] FamilyCounts = new int[LocalFaces.Length + 1];
        private static bool _prepared;
        private static bool _missingReported, _capacityReported;

        internal static void PrepareFonts()
        {
            if (_prepared) return;
            try
            {
                if (!Enabled()) return;
                _prepared = true;
                var directory = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                if (string.IsNullOrEmpty(directory)) return;
                foreach (var face in LocalFaces)
                {
                    try
                    {
                        var path = Path.Combine(directory, face.FileName);
                        if (!File.Exists(path)) continue;
                        var bytes = ReadFontFile(path);
                        var coverage = SongTitleFontCoverage.Read(bytes);
                        if (coverage == null) continue;
                        face.Bytes = bytes;
                        face.Coverage = coverage;
                    }
                    catch (Exception e)
                    {
                        ChartExtMod.Log?.Warning("[Fonts] Skipping " + face.FileName + ": " + e.GetType().Name);
                    }
                }
            }
            catch (Exception e) { Report(e); }
        }

        private static void LimitReached()
        {
            if (_capacityReported) return;
            _capacityReported = true;
            ChartExtMod.Log?.Warning("[Fonts] Fallback cache full. Keeping the current typeface.");
        }

        private static int ChooseFace(string content)
        {
            ReadFallback();
            if (_fallbackCoverage == null) return -1;
            if (CoversTitle(content, _fallbackCoverage)) return 0;
            for (int i = 0; i < LocalFaces.Length; ++i)
            {
                var local = LocalFaces[i];
                if (local.Coverage != null && CoversTitle(content, local.Coverage)) return i + 1;
            }
            if (!_missingReported)
            {
                _missingReported = true;
                ChartExtMod.Log?.Warning("[Fonts] No single fallback covers the whole label. Keeping original.");
            }
            return -1;
        }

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
            if (!keepLoaded) ReleaseLoading();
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
                return ResolveArtist(selection.IfceRef0041);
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
                if (published && !DisplaysTitle(text, artist)) { RestoreArtist(key); return; }
                var original = ArtistSource(text);
                Strings.Get(default(Strings.Key), out var locale);
                if (published) locale = text.targetLocalization;
                var fallback = SelectFamily(original, text.Style, artist, locale);
                if (fallback == null)
                {
                    RestoreArtist(key);
                    return;
                }
                if (Artists.Count >= 1024 && !Artists.ContainsKey(key)) { LimitReached(); return; }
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
                BindArtist(nodes[i]?.IfceRef0048, artist, published);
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
            try
            {
                BindArtists(card?.artistNameTexts, ResolveArtist(selection), published);
                if (!published && selection != null) return;
                string title = null;
                if (selection != null && Enabled()) TryResolveTitle(selection, out title, out _);
                BindArtists(card?.songNameTexts, title, published);
            }
            catch (Exception error) { Report(error); }
        }

        private static void BindPackTitle(Il2CppReferenceArray<TitleText> labels, PackData pack)
        {
            if (labels == null) return;
            string content = null;
            var library = CustomSongRuntime.Installed;
            if (pack != null && library != null)
            {
                PackId id = pack.IfceRef0261.Id;
                foreach (var candidate in library.Plan.Packs)
                {
                    if (candidate.RuntimePackId != id.Value) continue;
                    content = Strings.GetDynamic(DynamicStringTypeFlags.PackName, id).CreateString();
                    break;
                }
            }
            for (int i = 0; i < labels.Length; ++i)
            {
                var text = labels[i];
                if (text == null) continue;
                if (string.IsNullOrEmpty(content) ||
                    text.textParameters.Layout != TextParameters.ParameterLayout.DynamicString ||
                    !DisplaysTitle(text, content))
                    BindArtist(text, null);
                else
                    BindArtist(text, content, true);
            }
        }

        [HarmonyPatch(typeof(LargePack), "IfceLookup0121")]
        private static class SelectedPackTitle
        {
            [HarmonyPrepare] private static bool Prepare() => Enabled();
            [HarmonyPostfix] private static void Apply(LargePack __instance)
            {
                try { BindPackTitle(__instance.selectedPackTitle, __instance.IfceRef0262); }
                catch (Exception error) { Report(error); }
            }
        }

        [HarmonyPatch(typeof(SmallPack), "IfceLookup0122")]
        private static class OtherPackTitle
        {
            [HarmonyPrepare] private static bool Prepare() => Enabled();
            [HarmonyPostfix] private static void Apply(SmallPack __instance)
            {
                try { BindPackTitle(__instance.nonSelectedPackTitle, __instance.IfceRef0263); }
                catch (Exception error) { Report(error); }
            }
        }

        [HarmonyPatch(typeof(PackSelectButtonContainer), "IfceLookup0123")]
        private static class PackButtonTitle
        {
            [HarmonyPrepare] private static bool Prepare() => Enabled();
            [HarmonyPostfix] private static void Apply(PackSelectButtonContainer __instance)
            {
                try { BindPackTitle(__instance.packTitleText, __instance.IfceRef0264); }
                catch (Exception error) { Report(error); }
            }
        }

        // The persistent layer is idle both before _IA and after the leave animation.
        private sealed class LoadingText
        {
            internal object Request;
            internal TransitionLayer Layer;
            internal int Instance;
            internal long Generation;
            internal SongId Song;
            internal ChartDifficultyFlag Difficulty;
            internal string BaseName;
            internal bool Entered;
        }
        private static LoadingText _loading;

        private static string Illustrator(SongId song) =>
            Enabled() && CustomSongRuntime.TryGetSongByRuntimeId(song.Value, out _)
                ? Strings.GetDynamic(DynamicStringTypeFlags.JacketIllustratorName, song).CreateString() : null;

        private static void ReleaseLoading()
#if LAYER_CANVAS
        { return; }
#else
        {
            var binding = _loading;
            _loading = null;
            if (binding == null) return;
            try
            {
                var layer = binding.Layer;
                if (layer == null || layer.GetInstanceID() != binding.Instance) return;
                BindArtists(layer.artist, null, false);
                BindArtists(layer.illustratorName, null, false);
            }
            catch (Exception error) { Report(error); }
        }
#endif

        internal static void EndLoading(object request, bool completed = false)
        {
            var binding = _loading;
            if (binding == null || !ReferenceEquals(request, binding.Request)) return;
            if (completed && binding.Entered)
            {
                binding.Request = null; // The layer can still be leaving.
                return;
            }
            ReleaseLoading();
        }

        internal static void TickLoadingArtist(TransitionLayer entering = null)
#if LAYER_CANVAS
        { return; }
#else
        {
            var binding = _loading;
            if (binding == null) return;
            try
            {
                var layer = binding.Layer;
                if (entering != null && entering != layer) return;
                if (layer == null || layer != TransitionLayer.IfceRef0127 || layer.GetInstanceID() != binding.Instance ||
                    CustomSongRuntime.Generations.Active?.Number != binding.Generation)
                {
                    ReleaseLoading();
                    return;
                }
                int phase = (int)layer.IfceRef0041;
                if (phase == 0 && !binding.Entered) return;
                if (phase < 1 || phase > 3)
                {
                    ReleaseLoading();
                    return;
                }
                if (binding.Entered) return;
                var payload = GameScene.IfceRef0088;
                if (payload == null || payload.IfceRef0070.Id.Value != binding.Song.Value ||
                    payload.IfceRef0071 != binding.Difficulty ||
                    !string.Equals(payload.IfceRef0070.BaseName, binding.BaseName, StringComparison.Ordinal))
                {
                    ReleaseLoading();
                    return;
                }
                binding.Entered = true;
                BindArtists(layer.artist, ResolveArtist(binding.Song), true);
                BindArtists(layer.illustratorName, Illustrator(binding.Song), true);
            }
            catch (Exception error) { ReleaseLoading(); Report(error); }
        }
#endif

        private static bool Enabled()
        {
            var build = BuildProfile.Current;
            return BuildProfile.Supports(NativeCapability.CustomSong) &&
                build.SupportsFeature(VerifiedFeature.SongTitleFontFallback);
        }

        private static bool TryResolveTitle(Selection selection, out string title, out Strings.Localization locale)
        {
            if (selection != null) return TryResolveTitle(selection.IfceRef0041, out title, out locale);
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
            if (assets == null || assets.Length == 0 || slot < 0) return null;
            Asset primary = slot < assets.Length ? assets[slot] ?? assets[0] : assets[0];
            if (primary == null) return null;

            int id = primary.GetInstanceID();
            if (!OriginalCoverage.TryGetValue(id, out var coverage))
            {
                if (OriginalCoverage.Count >= SourceLimit) { LimitReached(); return null; }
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

            int face = ChooseFace(title);
            if (face < 0) return null;

            var settings = original.settings;
            float multiplier = primary.PointSizeMultiplier;
            if (settings == null || !float.IsFinite(multiplier) || multiplier <= 0f)
                return null;
            var key = (settings.GetInstanceID(), (int)original.behaviours, multiplier, face);
            if (PrivateFamilies.TryGetValue(key, out Family result)) return result;
            if (FamilyCounts[face] >= FamilyLimit) { LimitReached(); return null; }
            var bytesForFace = _fallbackBytes;
            if (face > 0)
            {
                var local = LocalFaces[face - 1];
                bytesForFace = local.Shared ??= new Il2CppStructArray<byte>(local.Bytes);
                local.Bytes = null;
            }

            var fallback = ScriptableObject.CreateInstance<Asset>();
            fallback.Identifier = face == 0 ? "IFCE.SongTitle.ExternalFallback" : "IFCE.Local." + face;
#if LAYER_CANVAS
            fallback.rawByteCache = bytesForFace;
#else
            fallback.RawBytes = bytesForFace;
#endif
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
            ++FamilyCounts[face];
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
                if (titles == null || titles.Length == 0 || titles[0]?.IfceRef0048 == null) return null;
                var style = titles[0].IfceRef0048.Style;
                for (int i = 1; i < titles.Length; i++)
                    if (titles[i]?.IfceRef0048 == null || titles[i].IfceRef0048.Style != style) return null;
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

        internal static TitleFamilies PrepareLoadingTitle(TransitionLayer layer, SongInfo info,
            ChartDifficultyFlag difficulty, object request)
#if LAYER_CANVAS
        { return null; }
#else
        {
            ReleaseLoading();
            var song = info.Id;
            try
            {
                if (layer == null || !Enabled() || !CustomSongRuntime.TryGetSongByRuntimeId(song.Value, out _) ||
                    CustomSongRuntime.Generations.Active is not { } generation) return null;
                _loading = new LoadingText
                {
                    Request = request, Layer = layer, Instance = layer.GetInstanceID(), Song = song,
                    Generation = generation.Number, Difficulty = difficulty, BaseName = info.BaseName
                };
                BindArtists(layer.artist, ResolveArtist(song), false);
                // The illustrator container is also cloned by the chart credit.
                // Wait for actual published text before binding that label.
            }
            catch (Exception error) { ReleaseLoading(); Report(error); }
            return TitleFamilies.Begin(song, layer.songTitle, layer.defaultSongFontFamily, layer.tokonagiFontFamily,
                family => layer.defaultSongFontFamily = family, family => layer.tokonagiFontFamily = family);
        }
#endif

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
            try { BindArtists(scene.artistText, ResolveArtist(song), false); BindArtist(scene.illustratorText?.IfceRef0048, Illustrator(song)); }
            catch (Exception error) { Report(error); }
            return TitleFamilies.Begin(song, scene.songTitle, scene.defaultSongFontFamily, scene.tokonagiFontFamily,
                family => { if (scene != null) scene.defaultSongFontFamily = family; },
                family => { if (scene != null) scene.tokonagiFontFamily = family; });
        }

        internal static TitleFamilies ApplyReadyRehearsalTitle(StorySongTransitionScene scene, SongId song)
        {
            try { BindArtists(scene.artistText, ResolveArtist(song), true); BindArtist(scene.illustratorText?.IfceRef0048, Illustrator(song), true); }
            catch (Exception error) { Report(error); }
            var nodes = scene.songTitle;
            if (nodes == null || nodes.Length != 2 || !TryResolveTitle(song, out var content, out _)) return null;
            var title = nodes[0]?.IfceRef0048;
            var shadow = nodes[1]?.IfceRef0048;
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
                var payload = ResultsScene.IfceRef0072;
                if (payload == null || !CustomSongRuntime.TryGetSongByRuntimeId(payload.IfceRef0070.Id.Value, out _)) return;
                try { BindArtists(__instance.textMapping?.Artist, payload.IfceRef0070.Id); }
                catch (Exception error) { Report(error); }
                var titles = __instance.textMapping?.SongTitle;
                if (titles == null || titles.Length == 0 || titles[0] == null) return;
                var style = titles[0].Style;
                for (int i = 1; i < titles.Length; i++)
                    if (titles[i] == null || titles[i].Style != style) return;
                __state = TitleFamilies.Begin(payload.IfceRef0070.Id, style, __instance.defaultSongFontFamily,
                    __instance.tokonagiFontFamily, family => __instance.defaultSongFontFamily = family,
                    family => __instance.tokonagiFontFamily = family);
            }

            [HarmonyFinalizer]
            private static void Restore(TitleFamilies __state) => __state?.Dispose();
        }

        [HarmonyPatch(typeof(LargeSongCard), "IfceLookup0124")]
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
                    string copyright = __0 != null && Enabled() &&
                        CustomSongRuntime.TryGetSongByRuntimeId(__0.IfceRef0041.Value, out var song)
                        ? song.Copyright : null;
                    // The native card suppresses copyright strings of length 0 or 1.
                    BindArtist(__instance?.copyrightText?.IfceRef0048, copyright?.Length > 1 ? copyright : null);
                }
                catch (Exception error) { Report(error); }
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

        [HarmonyPatch(typeof(SmallSongCard), "IfceLookup0073")]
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
