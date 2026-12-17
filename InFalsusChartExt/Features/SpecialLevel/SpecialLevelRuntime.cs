using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Runtime;
using UnityEngine;
#if MELONLOADER
using Il2Cpp;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.Scenes.Game.UI;
using Il2Cppifapp.Game.Scenes.SongSelect;
using C2D = Il2Cppifapp.Game.UI.Common.Constrained2D;
using TransitionLayer = Il2Cpp.SongTransitionLayer;
using PackSongCardMember = Il2Cppifapp.Game.PackSongCardMember;
#elif BEPINEX
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.Scenes.Game.UI;
using ifapp.Game.Scenes.SongSelect;
using C2D = ifapp.Game.UI.Common.Constrained2D;
#if LAYER_CANVAS
using TransitionLayer = global::ifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using TransitionLayer = global::SongTransitionLayer;
#endif
using PackSongCardMember = ifapp.Game.PackSongCardMember;
#endif

namespace InFalsusChartExt
{
    /// <summary>
    /// Draws <c>SongChartInfo.LevelSectionIndicator</c> wherever the game
    /// prints a difficulty number. Every hook is a postfix on a normal managed
    /// UI refresh; the original method, rating, chart data and judgements are
    /// left untouched.
    /// </summary>
    internal static class SpecialLevelRuntime
    {
        private struct FontState
        {
            public Il2CppFastText.Data.FastTextFontFamily Family;
            public int Localization;
            public Il2CppFastText.FastText Owner;
            public int InstanceId;
            public Il2CppFastText.Data.FastTextFontFamily Source, Resolved;
            public int SourceLocale, Style;
            public string Value;
        }

        private static readonly Dictionary<IntPtr, FontState> Originals =
            new Dictionary<IntPtr, FontState>();
        private sealed class AppliedState
        {
            internal Il2CppFastText.FastText Owner;
            internal int InstanceId;
            internal string Text;
            internal string Display;
            internal int Style, Locale;
            internal IntPtr Layout, Family;
        }
        private static readonly Dictionary<IntPtr, AppliedState> Applied = new();
        private static Il2CppFastText.FastText _lastDonor;
        private sealed class PendingLevel
        {
            public SongSelectDifficultyButton Button;
            public ChartDifficultyFlag Difficulty;
            public int Level;
            public long At;
        }
        private static readonly List<PendingLevel> Pending =
            new List<PendingLevel>();
        private const long PendingLifetime = 800;
        private const int PendingLimit = 12;
        private static SongInfo _currentSong;
        private static SongSelectScene _selectionScene;
        private static SongInfoContainer _hud;
        private static TransitionLayer _transition;
        private static ResultsJacketContainer _results;
        private static int _currentSlot = -1;
        private static bool _hasCurrent;
        private static int _logs;
        private static int _errors;
        private static int _lastGuiFrame = -1;
        private static bool _needBindings = true;

        // Cache only the decision, never the native label or its owner.
        private static (long Library, ushort Song, int Slot, IntPtr Hud, bool Replay)? _hudKey;
        private static bool _ordinaryHud;

        internal static void RequestBindings()
        {
            _hudKey = null;
            _needBindings = true;
        }

        internal static void BindHud(SongInfoContainer hud)
        {
            _hudKey = null;
            _hud = hud;
        }
        internal static void BindTransition(TransitionLayer layer) => _transition = layer;
        internal static void BindResults(ResultsJacketContainer jacket) => _results = jacket;
        private static bool _lateInstalled;

        internal static void ResetForScene() => ResetForScene(false);

        internal static void ResetForChart() => ResetForScene(true);

        private static void ResetForScene(bool preserveActiveSelection)
        {
            SongTitleFontFallback.ClearArtists(preserveActiveSelection);
            SceneKey? selectionHandle = preserveActiveSelection && _selectionScene != null &&
                _selectionScene.gameObject.activeInHierarchy && _selectionScene.gameObject.scene.isLoaded
                ? _selectionScene.gameObject.scene.IdentityKey() : null;
            if (!selectionHandle.HasValue)
                _selectionScene = null;
            foreach (var entry in new List<KeyValuePair<IntPtr, FontState>>(Originals))
            {
                FontState state = entry.Value;
                if (InSelectionScene(state.Owner, selectionHandle)) continue;
                if (IsFontOwnerAlive(state)) RestoreFont(state.Owner);
                else Originals.Remove(entry.Key);
            }
            foreach (var entry in new List<KeyValuePair<IntPtr, AppliedState>>(Applied))
            {
                AppliedState state = entry.Value;
                if (InSelectionScene(state.Owner, selectionHandle)) continue;
                try
                {
                    if (state.Owner != null && state.Owner.GetInstanceID() == state.InstanceId &&
                        !string.IsNullOrEmpty(state.Text))
                    {
                        state.Owner.SetTextNonLocalized(state.Text, Il2CppFastText.FastText.UpdateType.Default);
                        state.Owner.EnsureDirtyFlagsProcessed();
                    }
                }
                catch (Exception e) { Guard("scene label restore", e); }
                Applied.Remove(entry.Key);
            }
            RequestBindings();
            Pending.Clear();
            _lastDonor = null;
            _hud = null;
            _transition = null;
            _results = null;
            // Selection state must survive the song-select -> gameplay
            // scene transition; the next selection overwrites it.
        }

        private static bool InSelectionScene(Component owner, SceneKey? selectionHandle) =>
            selectionHandle.HasValue && owner != null && owner.gameObject.scene.IdentityKey() == selectionHandle;

        internal static void Tick()
        {
            SongTitleFontFallback.TickLoadingArtist();
            if (!_hasCurrent && !ReplayNativeWatch.HasDifficultyPresentation) return;
            if (_lastGuiFrame == Time.frameCount) return;
            _lastGuiFrame = Time.frameCount;
            // A scene can already contain labels when ownership is published.
            // Only probe missing owners once per lifecycle notification.
            bool discover = _needBindings;
            _needBindings = false;
            try
            {
                TickHud(discover);
                TickTransition(discover);
                TickResults(discover);
            }
            catch (Exception e)
            {
                Guard("special-level tick", e);
            }
        }

        internal static void InstallLateApply()
        {
            if (_lateInstalled) return;
            try
            {
                Canvas.willRenderCanvases +=
                    DelegateSupport.ConvertDelegate<
                        Canvas.WillRenderCanvases>(
                        new Action(OnWillRenderCanvases));
                _lateInstalled = true;
            }
            catch (Exception e)
            {
                Guard("late apply install", e);
            }
        }

        private static void OnWillRenderCanvases()
        {
            Tick();
        }

        internal static void OnGUI()
        {
            if (!_lateInstalled) Tick();
        }

        private static void TickHud(bool discover)
        {
            try
            {
                if (_hud == null ||
                    _hud.Pointer == IntPtr.Zero ||
                    !_hud.gameObject.activeInHierarchy)
                {
                    if (!discover) return;
                    var huds = UnityEngine.Object.FindObjectsOfType<
                        SongInfoContainer>();
                    _hudKey = null;
                    _hud = null;
                    if (huds != null)
                    {
                        for (int i = 0; i < huds.Length; i++)
                        {
                            SongInfoContainer candidate = huds[i];
                            if (candidate != null &&
                                candidate.Pointer != IntPtr.Zero &&
                                candidate.gameObject.activeInHierarchy)
                            {
                                _hud = candidate;
                                break;
                            }
                        }
                    }
                }
                if (!TryPresentation(_hud, out var song, out int slot, out _, out bool replay)) return;
                if (CanSkipOrdinaryHud(_hud, song, slot, replay)) return;
                ApplyTextArray(
                    _hud.difficultyLevelText,
                    song, slot,
                    DonorFromHud(_hud), true);
            }
            catch (Exception e)
            {
                Guard("hud tick", e);
            }
        }

        private static bool CanSkipOrdinaryHud(SongInfoContainer hud, SongInfo song, int slot, bool replay)
        {
            try
            {
                var library = CustomSong.Lifecycle.CustomSongRuntime.Generations.Active;
                if (library == null || library.Retired || slot < 0 || slot > 3) return false;
                var key = (library.Number, (ushort)song.Id.Value, slot, hud.Pointer, replay);
                if (_hudKey != key)
                {
                    _hudKey = null;
                    // Do not cache a missing or still-initializing custom chart.
                    SongChartInfo chart = ChartOf(song, slot);
                    if (chart == null || !chart.Available) return false;
                    // Inspect the label itself even while the custom registry is switching.
                    string special = chart.LevelSectionIndicator;
                    _ordinaryHud = string.IsNullOrWhiteSpace(special) ||
                        special == chart.Rating.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    _hudKey = key;
                }
                if (!_ordinaryHud) return false;
                if (Applied.Count == 0 && Originals.Count == 0) return true;
                var labels = hud.difficultyLevelText;
                if (labels == null) return false;
                for (int i = 0; i < labels.Length; ++i)
                {
                    var text = labels[i];
                    if (text != null && (Applied.ContainsKey(text.Pointer) || Originals.ContainsKey(text.Pointer)))
                        return false;
                }
                return true;
            }
            catch
            {
                _hudKey = null;
                return false;
            }
        }

        private static void TickTransition(bool discover)
#if LAYER_CANVAS
        { return; }
#else
        {
            try
            {
                if (_transition == null ||
                    _transition.Pointer == IntPtr.Zero ||
                    !_transition.gameObject.activeInHierarchy)
                {
                    if (!discover) return;
                    var layers = UnityEngine.Object.FindObjectsOfType<
                        TransitionLayer>();
                    _transition = null;
                    if (layers != null)
                    {
                        for (int i = 0; i < layers.Length; i++)
                        {
                            TransitionLayer candidate = layers[i];
                            if (candidate != null &&
                                candidate.Pointer != IntPtr.Zero &&
                                candidate.gameObject.activeInHierarchy)
                            {
                                _transition = candidate;
                                break;
                            }
                        }
                    }
                }
                if (!TryPresentation(_transition, out var song, out int slot, out _, out _)) return;
                var elements = _transition.difficultyElements;
                ApplyConstrainedArray(
                    elements.LevelTextValue,
                    song, slot,
                    DonorFromTransition(_transition), true);
            }
            catch (Exception e)
            {
                Guard("transition tick", e);
            }
        }
#endif

        private static void TickResults(bool discover)
        {
            try
            {
                if (_results == null ||
                    _results.Pointer == IntPtr.Zero ||
                    !_results.gameObject.activeInHierarchy)
                {
                    if (!discover) return;
                    var containers = UnityEngine.Object.FindObjectsOfType<
                        ResultsJacketContainer>();
                    _results = null;
                    if (containers != null)
                    {
                        for (int i = 0; i < containers.Length; i++)
                        {
                            ResultsJacketContainer candidate = containers[i];
                            if (candidate != null &&
                                candidate.Pointer != IntPtr.Zero &&
                                candidate.gameObject.activeInHierarchy)
                            {
                                _results = candidate;
                                break;
                            }
                        }
                    }
                    if (_results == null)
                    {
                        var scenes = UnityEngine.Object.FindObjectsOfType<
                            ResultsScene>();
                        if (scenes != null)
                        {
                            for (int i = 0; i < scenes.Length; i++)
                            {
                                ResultsScene scene = scenes[i];
                                if (scene == null ||
                                    scene.Pointer == IntPtr.Zero ||
                                    !scene.gameObject.activeInHierarchy)
                                    continue;
                                _results = scene.resultsJacketContainer;
                                if (_results != null) break;
                            }
                        }
                    }
                }
                if (!TryPresentation(_results, out var song, out int slot, out _, out _)) return;
                Il2CppFastText.FastText donor =
                    DonorFromResults(_results);
                ApplyConstrained(
                    _results.coloredDifficultyNumber,
                    song, slot, donor, true);
                ApplyConstrainedArray(
                    _results.textsC2d,
                    song, slot, donor, true);
                ApplyTextArray(
                    _results.texts,
                    song, slot, donor);
            }
            catch (Exception e)
            {
                Guard("results tick", e);
            }
        }

        private static bool TryPresentation(Component component, out SongInfo song, out int slot,
            out ChartDifficultyFlag difficulty, out bool replay)
        {
            if (ReplayNativeWatch.TryDifficultyPresentation(component, out replay, out song, out slot, out difficulty))
                return true;
            if (replay || component == null || !_hasCurrent)
                return false;
            song = _currentSong;
            slot = _currentSlot;
            return true;
        }

        internal static int SlotOf(ChartDifficultyFlag difficulty)
        {
            switch (difficulty)
            {
                case ChartDifficultyFlag.Minimal: return 0;
                case ChartDifficultyFlag.Evolved: return 1;
                case ChartDifficultyFlag.Ultimate: return 2;
                case ChartDifficultyFlag.Forbidden: return 3;
                default: return -1;
            }
        }

        private static SongChartInfo ChartOf(
            SongInfo song,
            int slot)
        {
            try
            {
                var charts = song.ChartInfos;
                if (charts == null || slot < 0 || slot >= charts.Length)
                    return null;
                return charts[slot];
            }
            catch
            {
                return null;
            }
        }

        private static string SpecialOf(SongInfo song, int slot)
        {
            if (!IsCustomSong(song)) return null;
            SongChartInfo chart = ChartOf(song, slot);
            if (chart == null) return null;
            if (!chart.Available) return null;
            string special = chart.LevelSectionIndicator;
            if (string.IsNullOrWhiteSpace(special)) return null;
            if (special == chart.Rating.ToString(
                    System.Globalization.CultureInfo.InvariantCulture))
                return null;
            return special;
        }

        private static bool IsCustomSong(SongInfo song)
        {
            try
            {
                return CustomSong.Lifecycle.CustomSongRuntime
                    .TryGetSongByRuntimeId(
                        (ushort)song.Id.Value, out _);
            }
            catch
            {
                return false;
            }
        }

        private static string CurrentText(
            Il2CppFastText.FastText text)
        {
            try
            {
                return text.TextParameters.Param0_String;
            }
            catch
            {
                return null;
            }
        }

        private static bool HasNonAscii(string value)
        {
            for (int i = 0; i < value.Length; i++)
                if (value[i] > 0x7E) return true;
            return false;
        }

        private static void ApplyText(
            Il2CppFastText.FastText text,
            C2D constrained,
            SongInfo song,
            int slot,
            Il2CppFastText.FastText donor,
            bool force = false)
        {
            if (text == null || text.Pointer == IntPtr.Zero) return;
            if (donor == null)
                donor = _lastDonor;
            SongChartInfo chart = ChartOf(song, slot);
            string special = SpecialOf(song, slot);
            if (special == null)
            {
                string restoreRating = chart != null
                    ? chart.Rating.ToString(
                        System.Globalization.CultureInfo.InvariantCulture)
                    : null;
                if (Applied.TryGetValue(
                        text.Pointer, out AppliedState previous))
                {
                    // Prefer the current difficulty's own rating. A reused
                    // text component may have captured null/empty before the
                    // label was initialized; restoring "" made the pack card
                    // show nothing at all.
                    string restore = restoreRating;
                    if (string.IsNullOrEmpty(restore))
                        restore = previous.Owner != null && previous.InstanceId == text.GetInstanceID() ? previous.Text : null;
                    try
                    {
                        if (!string.IsNullOrEmpty(restore))
                        {
                            text.SetTextNonLocalized(
                                restore,
                                Il2CppFastText.FastText.UpdateType.Default);
                            text.EnsureDirtyFlagsProcessed();
                            if (constrained != null)
                                constrained.IfceRef0175();
                        }
                    }
                    catch (Exception e)
                    {
                        Guard("label restore", e);
                    }
                    Applied.Remove(text.Pointer);
                }
                RestoreFont(text);
                return;
            }

            string current = CurrentText(text);
            string rating = chart != null
                ? chart.Rating.ToString(
                    System.Globalization.CultureInfo.InvariantCulture)
                : null;
            if (!force &&
                (current == null ||
                 (current != rating && current != special)))
                return;

            // Check the live value as the native widget can rewrite a rating.
            // Preserve font/style changes even when the string is unchanged.
            if (current == special && Applied.TryGetValue(text.Pointer, out var shown) &&
                shown.Display == special && shown.InstanceId == text.GetInstanceID() &&
                (constrained == null || shown.Layout == constrained.Pointer) &&
                shown.Style == (int)text.Style && shown.Locale == (int)text.targetLocalization &&
                shown.Family == (text.fontFamilyAsset?.Pointer ?? IntPtr.Zero) &&
                (!HasNonAscii(special) || (Originals.TryGetValue(text.Pointer, out var font) &&
                 font.Resolved != null && (donor == null || donor == text || donor.fontFamilyAsset == null ||
                 (SongTitleFontFallback.ArtistSource(donor) == font.Source && (int)donor.targetLocalization == font.SourceLocale)))))
                return;

            if (current != special)
            {
                if (Applied.Count >= 1024) return;
                Applied[text.Pointer] = new AppliedState { Owner = text, InstanceId = text.GetInstanceID(), Text = current ?? string.Empty };
            }
            else if (!Applied.ContainsKey(text.Pointer))
            {
                if (Applied.Count >= 1024) return;
                Applied[text.Pointer] = new AppliedState { Owner = text, InstanceId = text.GetInstanceID(), Text = rating ?? string.Empty };
            }

            if (HasNonAscii(special))
            {
                SwapFont(text, donor, special);
                if (donor != null) _lastDonor = donor;
            }
            else
                RestoreFont(text);

            try
            {
                text.SetTextNonLocalized(
                    special,
                    Il2CppFastText.FastText.UpdateType.Default);
                text.EnsureDirtyFlagsProcessed();
            }
            catch (Exception e)
            {
                Guard("label text", e);
                return;
            }
            if (constrained != null)
            {
                try { constrained.IfceRef0175(); } catch { return; }
            }
            if (Applied.TryGetValue(text.Pointer, out var written))
            {
                written.Display = special;
                written.Layout = constrained?.Pointer ?? IntPtr.Zero;
                written.Style = (int)text.Style;
                written.Locale = (int)text.targetLocalization;
                written.Family = text.fontFamilyAsset?.Pointer ?? IntPtr.Zero;
            }
            if (_logs++ < 5)
            {
                ChartExtMod.Log.Msg(
                    $"[ChartExt] sp '{special}' slot={slot}");
            }
        }

        private static void SwapFont(
            Il2CppFastText.FastText text,
            Il2CppFastText.FastText donor, string special)
        {
            try
            {
                IntPtr key = text.Pointer;
                int instance = text.GetInstanceID();
                if (!Originals.TryGetValue(key, out FontState captured) ||
                    captured.InstanceId != instance || !IsFontOwnerAlive(captured))
                {
                    Originals.Remove(key);
                    if (Originals.Count >= 1024) return;
                    captured = new FontState
                    {
                        Family = text.fontFamilyAsset,
                        Localization = (int)text.targetLocalization,
                        Owner = text,
                        InstanceId = instance,
                    };
                }
                // Never resolve against a replacement left on a recycled card.
                var borrowed = donor != null && donor != text ? SongTitleFontFallback.ArtistSource(donor) : null;
                var source = borrowed != null ? borrowed : captured.Family;
                var locale = borrowed != null
                    ? donor.targetLocalization : (Il2CppStr.Strings.Localization)captured.Localization;
                var style = text.Style;
                if (captured.Value != special || captured.Source != source ||
                    captured.Style != (int)style || captured.SourceLocale != (int)locale ||
                    captured.Resolved == null)
                {
                    var resolved = source;
                    try
                    {
                        resolved = SongTitleFontFallback.SelectForLevel(source, style, special, locale) ?? source;
                    }
                    catch (Exception e) { Guard("level glyph coverage", e); }
                    captured.Source = source;
                    captured.SourceLocale = (int)locale;
                    captured.Style = (int)style;
                    captured.Value = special;
                    captured.Resolved = resolved;
                    Originals[key] = captured;
                }
                if (captured.Resolved != null && text.fontFamilyAsset != captured.Resolved)
                    SetFamily(text, captured.Resolved);
                if (text.targetLocalization != locale)
                    text.targetLocalization = locale;
            }
            catch (Exception e)
            {
                Guard("label font", e);
            }
        }

        private static void RestoreFont(
            Il2CppFastText.FastText text)
        {
            try
            {
                if (!Originals.TryGetValue(
                        text.Pointer, out FontState state))
                    return;
                if (!IsFontOwnerAlive(state) || text.GetInstanceID() != state.InstanceId)
                {
                    Originals.Remove(text.Pointer);
                    return;
                }
                SetFamily(text, state.Family);
                text.targetLocalization =
                    (Il2CppStr.Strings.Localization)state.Localization;
                text.EnsureDirtyFlagsProcessed();
                Originals.Remove(text.Pointer);
            }
            catch (Exception e)
            {
                Guard("label font restore", e);
            }
        }

        private static bool IsFontOwnerAlive(FontState state)
        {
            try
            {
                return state.Owner != null && state.Owner.Pointer != IntPtr.Zero &&
                    state.Owner.GetInstanceID() == state.InstanceId;
            }
            catch { return false; }
        }

        private static void SetFamily(
            Il2CppFastText.FastText text,
            Il2CppFastText.Data.FastTextFontFamily family)
        {
            try
            {
                text.SetFontFamilyAsset(family);
            }
            catch
            {
                text.fontFamilyAsset = family;
            }
        }

        private static void ApplyConstrained(
            C2D constrained,
            SongInfo song,
            int slot,
            Il2CppFastText.FastText donor,
            bool force = false)
        {
            if (constrained == null) return;
            Il2CppFastText.FastText text = null;
            try { text = constrained.IfceRef0048; } catch { }
            if (text == null) return;
            ApplyText(text, constrained, song, slot, donor, force);
        }

        private static void ApplyConstrainedArray(
            Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppReferenceArray<C2D> values,
            SongInfo song,
            int slot,
            Il2CppFastText.FastText donor,
            bool force = false)
        {
            if (values == null) return;
            for (int i = 0; i < values.Length; i++)
                ApplyConstrained(values[i], song, slot, donor, force);
        }

        private static void ApplyTextArray(
            Il2CppInterop.Runtime.InteropTypes.Arrays
                .Il2CppReferenceArray<Il2CppFastText.FastText> values,
            SongInfo song,
            int slot,
            Il2CppFastText.FastText donor,
            bool force = false)
        {
            if (values == null) return;
            for (int i = 0; i < values.Length; i++)
                ApplyText(values[i], null, song, slot, donor, force);
        }

        private static Il2CppFastText.FastText DonorFromCard(
            LargeSongCard card)
        {
            if (card == null) return null;
            try
            {
                var artists = card.artistNames;
                if (artists != null)
                    for (int i = 0; i < artists.Length; i++)
                        if (artists[i] != null) return artists[i];
            }
            catch { }
            try
            {
                var names = card.songNames;
                if (names != null)
                    for (int i = 0; i < names.Length; i++)
                        if (names[i] != null) return names[i];
            }
            catch { }
            return _lastDonor;
        }

        private static Il2CppFastText.FastText DonorFromHud(
            SongInfoContainer hud)
        {
            if (hud == null) return null;
            try
            {
                var artists = hud.songArtist;
                if (artists != null)
                    for (int i = 0; i < artists.Length; i++)
                        if (artists[i] != null) return artists[i];
            }
            catch { }
            try
            {
                var titles = hud.songTitle;
                if (titles != null)
                    for (int i = 0; i < titles.Length; i++)
                        if (titles[i] != null && titles[i].IfceRef0048 != null)
                            return titles[i].IfceRef0048;
            }
            catch { }
            return null;
        }

        private static Il2CppFastText.FastText DonorFromTransition(
            TransitionLayer layer)
#if LAYER_CANVAS
        { return null; }
#else
        {
            if (layer == null) return null;
            try
            {
                var artists = layer.artist;
                if (artists != null)
                    for (int i = 0; i < artists.Length; i++)
                        if (artists[i] != null && artists[i].IfceRef0048 != null)
                            return artists[i].IfceRef0048;
            }
            catch { }
            try
            {
                var titles = layer.songTitle;
                if (titles != null)
                    for (int i = 0; i < titles.Length; i++)
                        if (titles[i] != null && titles[i].IfceRef0048 != null)
                            return titles[i].IfceRef0048;
            }
            catch { }
            return null;
        }
#endif

        private static Il2CppFastText.FastText DonorFromSmall(
            SmallSongCard card)
        {
            if (card == null) return null;
            try { if (card.artistName != null) return card.artistName; }
            catch { }
            try { if (card.songName != null) return card.songName; }
            catch { }
            return null;
        }

        private static Il2CppFastText.FastText DonorFromResults(
            ResultsJacketContainer results)
        {
            if (results == null) return null;
            try
            {
                var texts = results.texts;
                if (texts != null)
                    for (int i = 0; i < texts.Length; i++)
                        if (texts[i] != null) return texts[i];
            }
            catch { }
            return null;
        }

        private static Il2CppFastText.FastText DonorFromPackCard(
            PackSongCardMember card)
        {
            if (card == null) return null;
            try
            {
                var names = card.songNameTexts;
                if (names != null)
                    for (int i = 0; i < names.Length; i++)
                        if (names[i] != null && names[i].IfceRef0048 != null)
                            return names[i].IfceRef0048;
            }
            catch { }
            try
            {
                var artists = card.artistNameTexts;
                if (artists != null)
                    for (int i = 0; i < artists.Length; i++)
                        if (artists[i] != null && artists[i].IfceRef0048 != null)
                            return artists[i].IfceRef0048;
            }
            catch { }
            return _lastDonor;
        }

        private static void ApplyPackCard(
            PackSongCardMember card,
            SongInfo song,
            int slot)
        {
            if (card == null) return;
            int effectiveSlot = EffectiveSlot(song, slot);
            C2D rating = null;
            C2D constrained = null;
            try { rating = card.ratingText; } catch { }
            try { constrained = card.constrained2D; } catch { }
            Il2CppFastText.FastText donor = DonorFromPackCard(card);
            if (rating != null)
                ApplyConstrained(
                    rating, song, effectiveSlot, donor, true);
            if (constrained != null &&
                (rating == null ||
                 constrained.Pointer != rating.Pointer))
                ApplyConstrained(
                    constrained, song, effectiveSlot, donor, true);
        }

        private static int EffectiveSlot(SongInfo song, int slot)
        {
            SongChartInfo current = ChartOf(song, slot);
            if (current != null && current.Available)
                return slot;
            for (int i = 0; i < 4; i++)
            {
                SongChartInfo candidate = ChartOf(song, i);
                if (candidate != null && candidate.Available)
                    return i;
            }
            return slot;
        }

        private static void RefreshScene(SongSelectScene scene)
        {
            if (scene == null) return;
            try
            {
                SongInfo song = scene.IfceRef0373;
                int slot = SlotOf(scene.IfceRef0057);
                _selectionScene = scene;
                _currentSong = song;
                _currentSlot = slot;
                _hasCurrent = true;
                LargeSongCard card = scene.largeSongCard;
                Il2CppFastText.FastText donor = DonorFromCard(card);
                if (card != null)
                    ApplyConstrainedArray(
                        card.difficultyNumbers, song, slot, donor, true);
                var buttons = scene.difficultyButtons;
                if (buttons != null)
                {
                    for (int i = 0; i < buttons.Length; i++)
                    {
                        SongSelectDifficultyButton button = buttons[i];
                        if (button == null) continue;
                        int buttonSlot = SlotOf(button.difficulty);
                        ApplyTextArray(
                            button.difficultyNumberText,
                            song, buttonSlot, donor, true);
                        ApplyConstrainedArray(
                            button.difficultyNumberTextC2D,
                            song, buttonSlot, donor, true);
                    }
                }
            }
            catch (Exception e)
            {
                Guard("song-select refresh", e);
            }
        }

        private static void Guard(string what, Exception e)
        {
            if (_errors++ < 6)
                ChartExtMod.Log.Warning(
                    "[ChartExt] sp " + what + " failed: " +
                    e.GetType().Name + ": " + e.Message);
        }

        [HarmonyPatch(typeof(LargeSongCard), "IfceLookup0124")]
        private static class LargeCardPatch
        {
            [HarmonyPostfix]
            private static void Postfix(LargeSongCard __instance)
            {
                try
                {
                    if (__instance == null) return;
                    IfceRef0012.IfceRef0259 selection = null;
                    try { selection = __instance.IfceRef0374; } catch { }
                    if (selection == null)
                    {
                        try { selection = __instance.IfceRef0041; } catch { }
                    }
                    if (selection == null)
                    {
                        if (!_hasCurrent) return;
                        ApplyConstrainedArray(
                            __instance.difficultyNumbers,
                            _currentSong, _currentSlot,
                            DonorFromCard(__instance), true);
                        ApplyPending(_currentSong);
                        return;
                    }
                    SongInfo song = selection.IfceRef0001;
                    int slot = SlotOf(selection.IfceRef0042);
                    ApplyConstrainedArray(
                        __instance.difficultyNumbers,
                        song, slot, DonorFromCard(__instance), true);
                    _currentSong = song;
                    _currentSlot = slot;
                    _hasCurrent = true;
                    ApplyPending(song);
                }
                catch (Exception e)
                {
                    Guard("large card", e);
                }
            }
        }

        [HarmonyPatch]
        private static class DifficultyButtonPatch
        {
            [HarmonyPrepare]
            private static bool Prepare()
            {
                return TargetMethod() != null;
            }

            [HarmonyTargetMethod]
            private static MethodBase TargetMethod()
            {
                var profile = NativeAbiProfileStore.Selected;
                var name = profile.String("Appearance","difficultyBind");
                var expected = profile.StringArray("Appearance","difficultyParameters");
                MethodInfo found = null;
                foreach (var method in typeof(SongSelectDifficultyButton).GetMethods(
                             BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    if (method.Name != name || method.ReturnType != typeof(void) || method.IsGenericMethod) continue;
                    var parameters = method.GetParameters();
                    if (parameters.Length != expected.Length) continue;
                    bool match = true;
                    for (int i = 0; i < expected.Length; ++i)
                    {
                        string actual = parameters[i].ParameterType.FullName;
#if MELONLOADER
                        if (actual.StartsWith("Il2Cpp", StringComparison.Ordinal)) actual = actual.Substring(6);
#endif
                        if (actual != expected[i]) match = false;
                    }
                    if (!match) continue;
                    if (found != null) return null;
                    found = method;
                }
                return found;
            }

            [HarmonyPostfix]
            private static void Postfix(
                SongSelectDifficultyButton __instance,
                object[] __args)
            {
                try
                {
                    if (__instance == null) return;
                    int level = 0;
                    if (__args != null)
                    {
                        for (int i = 0; i < __args.Length; i++)
                        {
                            if (__args[i] is int value)
                            {
                                level = value;
                                break;
                            }
                        }
                    }
                    if (Pending.Count >= PendingLimit)
                        Pending.RemoveAt(0);
                    Pending.Add(new PendingLevel
                    {
                        Button = __instance,
                        Difficulty = __instance.difficulty,
                        Level = level,
                        At = Environment.TickCount64,
                    });
                }
                catch (Exception e)
                {
                    Guard("difficulty button", e);
                }
            }
        }

        private static void ApplyPending(SongInfo song)
        {
            SongSelectScene scene = _selectionScene;
            if (scene == null || scene.IfceRef0373?.Id.Value != song?.Id.Value)
                return;
            var buttons = scene.difficultyButtons;
            if (buttons == null)
                return;
            var donor = DonorFromCard(scene.largeSongCard);
            long now = Environment.TickCount64;
            for (int i = Pending.Count - 1; i >= 0; i--)
            {
                PendingLevel pending = Pending[i];
                if (now - pending.At > PendingLifetime)
                {
                    Pending.RemoveAt(i);
                    continue;
                }
                if (pending.Button == null) continue;
                int pendingSlot = SlotOf(pending.Difficulty);
                if ((uint)pendingSlot >= (uint)buttons.Length ||
                    buttons[pendingSlot]?.Pointer != pending.Button.Pointer)
                    continue;
                SongChartInfo chart = ChartOf(song, pendingSlot);
                if (chart == null || chart.Rating != pending.Level)
                    continue;
                ApplyTextArray(
                    pending.Button.difficultyNumberText,
                    song, pendingSlot, donor, true);
                ApplyConstrainedArray(
                    pending.Button.difficultyNumberTextC2D,
                    song, pendingSlot, donor, true);
                Pending.RemoveAt(i);
            }
        }

        [HarmonyPatch(typeof(SongInfoContainer), "IfceLookup0142")]
        private static class HudPatch
        {
            [HarmonyPostfix]
            private static void Postfix(SongInfoContainer __instance)
            {
                BindHud(__instance);
                try
                {
                    if (!TryPresentation(__instance, out var song, out int slot, out _, out _)) return;
                    ApplyTextArray(
                        __instance.difficultyLevelText,
                        song, slot,
                        DonorFromHud(__instance), true);
                }
                catch (Exception e)
                {
                    Guard("hud postfix", e);
                }
            }
        }

#if LAYER_CANVAS
        [HarmonyPatch(typeof(TransitionLayer), "IfceLookup0157")]
        private static class TransitionPatch
        {
            [HarmonyPrefix] private static void Before() => LayerLoadingView.Clear();
            [HarmonyPostfix] private static void Bind(TransitionLayer __instance, ref SongInfo __0, ChartDifficultyFlag __1)
            {
                try { LayerLoadingView.Bind(__instance, __0, __1, SpecialOf(__0, SlotOf(__1))); }
                catch (Exception e) { LayerLoadingView.Clear(); Guard("transition", e); }
            }
        }

        [HarmonyPatch(typeof(TransitionLayer), "OnDisable")]
        private static class LayerDisabled
        {
            [HarmonyPrefix] private static void Release(TransitionLayer __instance) => LayerLoadingView.Release(__instance);
        }

        [HarmonyPatch(typeof(TransitionLayer), "OnDestroy")]
        private static class LayerDestroyed
        {
            [HarmonyPrefix] private static void Release(TransitionLayer __instance) => LayerLoadingView.Release(__instance);
        }
#else
        [HarmonyPatch(typeof(TransitionLayer), "IfceLookup0157")]
        private static class TransitionPatch
        {
            [HarmonyPostfix]
            private static void Postfix(TransitionLayer __instance)
            {
                SongTitleFontFallback.TickLoadingArtist(__instance);
                BindTransition(__instance);
                try
                {
                    if (!TryPresentation(__instance, out var song, out int slot, out _, out _)) return;
                    var elements = __instance.difficultyElements;
                    ApplyConstrainedArray(
                        elements.LevelTextValue,
                        song, slot,
                        DonorFromTransition(__instance), true);
                }
                catch (Exception e)
                {
                    Guard("transition postfix", e);
                }
            }
        }

        [HarmonyPatch(typeof(TransitionLayer), "IfceLookup0143")]
        private static class TransitionAfterDivePatch
        {
            [HarmonyPostfix]
            private static void Postfix(TransitionLayer __instance)
            {
                BindTransition(__instance);
                try
                {
                    if (!TryPresentation(__instance, out var song, out int slot, out _, out _)) return;
                    var elements = __instance.difficultyElements;
                    ApplyConstrainedArray(
                        elements.LevelTextValue,
                        song, slot,
                        DonorFromTransition(__instance), true);
                }
                catch (Exception e)
                {
                    Guard("transition after dive postfix", e);
                }
            }
        }
#endif

        [HarmonyPatch(typeof(ResultsJacketContainer), "IfceLookup0144")]
        private static class ResultsPatch
        {
            [HarmonyPrefix]
            private static void Prefix(ResultsJacketContainer __instance) =>
                DifficultyPageAppearance.BeforeFrameBinding(__instance);

            [HarmonyPostfix]
            private static void Postfix(ResultsJacketContainer __instance)
            {
                BindResults(__instance);
                try
                {
                    bool apply = TryPresentation(__instance, out var song, out int slot, out var difficulty, out bool replay);
                    if (!replay)
                        DifficultyPageAppearance.RefreshResults(__instance);
                    else if (apply)
                        DifficultyPageAppearance.RefreshResults(__instance, song.Id.Value, difficulty);
                    if (!apply) return;
                    Il2CppFastText.FastText donor =
                        DonorFromResults(__instance);
                    ApplyConstrained(
                        __instance.coloredDifficultyNumber,
                        song, slot, donor, true);
                    ApplyTextArray(
                        __instance.texts,
                        song, slot, donor);
                }
                catch (Exception e)
                {
                    Guard("results postfix", e);
                }
            }
        }

        [HarmonyPatch(typeof(SmallSongCard), "IfceLookup0073")]
        private static class SmallCardPatch
        {
            [HarmonyPostfix]
            private static void Postfix(SmallSongCard __instance)
            {
                try
                {
                    if (__instance == null) return;
                    IfceRef0012.IfceRef0259 selection = null;
                    try { selection = __instance.IfceRef0058; } catch { }
                    if (selection == null) return;
                    SongInfo song = selection.IfceRef0001;
                    int slot = SlotOf(selection.IfceRef0042);
                    Il2CppFastText.FastText donor =
                        DonorFromSmall(__instance);
                    ApplyConstrained(
                        __instance.difficultyLevel,
                        song, slot, donor, true);
                    ApplyText(
                        __instance.sectionIndicatorText,
                        null, song, slot, donor, true);
                }
                catch (Exception e)
                {
                    Guard("small card", e);
                }
            }
        }

        [HarmonyPatch(typeof(PackSongCardMember), "IfceLookup0145")]
        private static class PackSongCardPatch
        {
            [HarmonyPrefix]
            private static void Prefix(PackSongCardMember __instance)
            {
                SongTitleFontFallback.BindPackArtist(__instance, null);
                DifficultyPageAppearance.BeforeFrameBinding(__instance);
            }

            [HarmonyPostfix]
            private static void Postfix(
                PackSongCardMember __instance,
                IfceRef0012.IfceRef0259 __1)
            {
                try
                {
                    if (__instance == null || __1 == null) return;
                    ApplyPackCard(__instance, __1.IfceRef0001, SlotOf(__1.IfceRef0042));
                }
                catch (Exception e)
                {
                    Guard("pack song card", e);
                }
            }
        }

        [HarmonyPatch(typeof(PackSongCardMember), "IfceLookup0146")]
        private static class PackSongCardAltPatch
        {
            [HarmonyPrefix]
            private static void Prefix(PackSongCardMember __instance, IfceRef0012.IfceRef0259 __1)
            {
                SongTitleFontFallback.BindPackArtist(__instance, __1);
                DifficultyPageAppearance.BeforeFrameBinding(__instance);
            }

            [HarmonyPostfix]
            private static void Postfix(
                PackSongCardMember __instance,
                IfceRef0012.IfceRef0259 __1)
            {
                SongTitleFontFallback.BindPackArtist(__instance, __1, published: true);
                DifficultyPageAppearance.ClearPack(__instance);
                try
                {
                    if (__instance == null || __1 == null) return;
                    ApplyPackCard(__instance, __1.IfceRef0001, SlotOf(__1.IfceRef0042));
                }
                catch (Exception e)
                {
                    Guard("pack song card alt", e);
                }
            }
        }

        [HarmonyPatch(typeof(PackSongCardMember), "IfceLookup0147")]
        private static class PackSongCardDifficultyPatch
        {
            [HarmonyPrefix]
            private static void Prefix(PackSongCardMember __instance) =>
                DifficultyPageAppearance.BeforeFrameBinding(__instance);

            [HarmonyPostfix]
            private static void Postfix(PackSongCardMember __instance, DataAccess __0)
            {
                DifficultyPageAppearance.RefreshPack(__instance, __0);
                try
                {
                    if (__instance == null) return;
                    IfceRef0012.IfceRef0259 selection = null;
                    try { selection = __instance.IfceRef0040; } catch { }
                    if (selection == null) return;
                    ApplyPackCard(
                        __instance, selection.IfceRef0001, SlotOf(selection.IfceRef0042));
                }
                catch (Exception e)
                {
                    Guard("pack song card difficulty", e);
                }
            }
        }

        [HarmonyPatch(typeof(SongSelectScene), "IfceLookup0071")]
        private static class SelectionPatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                SongSelectScene __instance,
                SongId __0,
                ChartDifficultyFlag __1)
            {
                try
                {
                    _currentSong = __instance.IfceRef0373;
                    _currentSlot = SlotOf(__1);
                    _hasCurrent = true;
                    RefreshScene(__instance);
                }
                catch (Exception e)
                {
                    Guard("selection song", e);
                }
            }
        }

        [HarmonyPatch(typeof(SongSelectScene), "IfceLookup0148")]
        private static class SelectionDifficultyPatch
        {
            [HarmonyPostfix]
            private static void Postfix(SongSelectScene __instance)
            {
                try { RefreshScene(__instance); }
                catch (Exception e)
                {
                    Guard("selection difficulty", e);
                }
            }
        }

        [HarmonyPatch(typeof(SongSelectScene), "IfceLookup0149")]
        private static class SelectionDifficultyAltPatch
        {
            [HarmonyPostfix]
            private static void Postfix(SongSelectScene __instance)
            {
                try { RefreshScene(__instance); }
                catch (Exception e)
                {
                    Guard("selection difficulty alt", e);
                }
            }
        }

    }
}
