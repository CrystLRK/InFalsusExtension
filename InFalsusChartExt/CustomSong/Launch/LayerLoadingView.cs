#if LAYER_CANVAS
using System;
using System.Collections.Generic;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2CppLowiro.LayerCanvas;
using Il2CppStr;
#else
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using Lowiro.LayerCanvas;
using Str;
#endif
using UnityEngine;
#if MELONLOADER
using Layer = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using Layer = ifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#endif

namespace InFalsusChartExt
{
    // The transition scene survives retry. Each assignment owns a fresh, reversible view.
    internal sealed class LayerLoadingView
    {
        private static LayerLoadingView _current;
        private readonly Layer _owner;
        private readonly List<Action> _restore = new();
        private LayerGroup _credit;
        private GameObject _root;
        private CustomChartPlan _chart;
        private static IntPtr _observedLayer;
        private static int _observedPhase;
        private static bool _reported;
        private long _id;
        private object _transfer;
        private ushort _songId;
        private string _baseName;
        private ChartDifficultyFlag _difficulty;
        private int _phase;
        private bool _complete;
        private readonly float _deadline = Time.realtimeSinceStartup + 60f;

        private LayerLoadingView(Layer owner) => _owner = owner;

        // Only called after the original assignment has returned. No native SongInfo& callback.
        internal static void Begin(Layer owner, SongInfo song, ChartDifficultyFlag difficulty, object transfer)
        {
            try
            {
                if (transfer == null || owner == null || owner != Layer.IfceRef0127 ||
                    song == null || !OwnedLoadingChartCredit.IsSupportedBuild()) return;
                Bind(owner, song, difficulty, transfer);
            }
            catch (Exception error) { Failed(error); }
        }

        private static void Bind(Layer owner, SongInfo song, ChartDifficultyFlag difficulty, object transfer)
        {
            var request = transfer as CustomChartLaunchRequest;
            var view = _current = new LayerLoadingView(owner)
            {
                _songId = song.Id.Value, _baseName = song.BaseName, _difficulty = difficulty,
                _id = request?.Id ?? 0, _transfer = request == null ? transfer : null
            };
            int language = ExtensionLocalization.CurrentLanguage;
            string author;
            if (transfer != null && CustomSongRuntime.TryGetSongByRuntimeId(view._songId, out var data))
            {
                if (data.BaseName != song.BaseName) { Clear(); return; }
                foreach (var chart in data.Charts)
                    if (chart.Difficulty == difficulty && chart.Slot == SpecialLevelRuntime.SlotOf(difficulty))
                    { view._chart = chart; break; }
                if (view._chart == null || (request != null && !ReferenceEquals(request.Chart, view._chart)) ||
                    !CustomSongRuntime.TryGetValidatedChart(view._chart, out _)) { Clear(); return; }
                author = view._chart.ChartDesigner(language);
                view.Difficulty(view._chart.Appearance, SpecialLevelRuntime.LoadingSpecial(song, difficulty));
                view.Font(owner.songTitle, Strings.GetDynamic(DynamicStringTypeFlags.SongTitle, song.Id).CreateString());
                view.Font(owner.artist, Strings.GetDynamic(DynamicStringTypeFlags.SongArtist, song.Id).CreateString());
                view.Font(owner.illustratorName, Strings.GetDynamic(DynamicStringTypeFlags.JacketIllustratorName, song.Id).CreateString());
            }
            else
            {
                if (request != null) { Clear(); return; }
                var original = OwnedLoadingChartCredit.FindOfficialSong(song);
                if (original == null) { Clear(); return; }
                author = OwnedLoadingChartCredit.ReadOfficialAuthor(original, difficulty);
                if (string.IsNullOrWhiteSpace(author)) { Clear(); return; }
            }
            if (!string.IsNullOrWhiteSpace(author))
                view.Credit(ExtensionLocalization.Get(ExtensionLocalization.Key.LoadingChartDesigner, language), author);
        }

        private void Credit(string caption, string author)
        {
            var donor = _owner.illustratorContainer;
            if (donor == null || _owner.illustratorName == null) return;
            int valueIndex = _owner.illustratorName.transform.GetSiblingIndex();
            _root = UnityEngine.Object.Instantiate(donor.gameObject, donor.transform.parent, false);
            _root.name = "IFCE.ChartDesigner";
            _root.SetActive(true);
            _credit = _root.GetComponent<LayerGroup>();
            _credit.Position = Mirror(donor.Position);
            _credit.Opacity = donor.Opacity;
            for (int i = 0; i < _root.transform.childCount; ++i)
            {
                var child = _root.transform.GetChild(i);
                var text = child.GetComponent<TextNode>();
                if (text != null)
                {
                    text.Position = Mirror(text.Position);
                    text.HorizontalAlignment = TextHorizontalAlignment.Left;
                    string content = i == valueIndex ? author : caption;
                    text.SetTextSourceExplicit(TextSource.Direct(content));
                    Font(text, content);
                }
                var plate = child.GetComponent<SpriteNode>();
                if (plate != null)
                {
                    plate.Position = Mirror(plate.Position);
                    plate.Scale = Mirror(plate.Scale);
                }
            }
        }

        private static Vector2 Mirror(Vector2 p) => new(-p.x, p.y);

        private void Font(TextNode target, string content)
        {
            if (target == null || string.IsNullOrEmpty(content)) return;
            var original = target.Font;
            var family = SongTitleFontFallback.ForLayer(target, content);
            if (family == null) return;
            _restore.Add(() => { if (target != null && target.Font == family) target.Font = original; });
            target.Font = family;
        }

        private void Label(TextNode node, string value)
        {
            if (node == null || string.IsNullOrEmpty(value)) return;
            string original = node.GetAuthoringText();
            _restore.Add(() => { if (node != null && node.GetAuthoringText() == value) node.SetAuthoringText(original); });
            node.SetAuthoringText(value);
            Font(node, value);
        }

        private void Difficulty(DifficultyAppearance style, string special)
        {
            var parts = _owner.difficultyElements;
            Label(parts.LevelTextValue, special);
            if (style == null) return;
            int index = CustomSongSchema.LanguageIndex((int)Strings.GetCurrentLocalization());
            var name = parts.DifficultyTextValue;
            Label(name, style.ReadName(index, abbreviated: false));
            if (style.TitleColor is not DifficultyTitleRgb rgb) return;
            var tint = new Color(rgb.Red / 255f, rgb.Green / 255f, rgb.Blue / 255f);
            if (name != null)
            {
                Color before = name.Color;
                Color applied = new(tint.r, tint.g, tint.b, before.a);
                _restore.Add(() => { if (name != null && name.Color == applied) name.Color = before; });
                name.Color = applied;
            }
            foreach (var node in new[] { parts.Bg, parts.Screen, parts.LevelBg, parts.Seperator,
                parts.Box, parts.JacketBg, parts.JacketFrame, parts.BackgroundGlow, parts.BackgroundLines })
            {
                if (node == null) continue;
                var prior = node.ColorEffect;
                var before = node.EffectColor;
                _restore.Add(() =>
                {
                    if (node == null || node.ColorEffect != SpriteColorEffect.Tint || node.EffectColor != tint) return;
                    node.ColorEffect = prior;
                    node.EffectColor = before;
                });
                node.EffectColor = tint;
                node.ColorEffect = SpriteColorEffect.Tint;
            }
        }

        internal static void Finish(long id, bool abort)
        {
            if (id != 0 && _current?._id == id) _current.End(abort);
        }

        internal static void Finish(object transfer, bool abort)
        {
            if (transfer != null && ReferenceEquals(_current?._transfer, transfer)) _current.End(abort);
        }

        private void End(bool abort)
        {
            if (abort) Clear();
            else { _complete = true; _transfer = null; }
        }

        private static void Failed(Exception error)
        {
            Clear();
            if (_reported) return;
            _reported = true;
            ChartExtMod.Log.Warning("[Loading] " + error.Message);
        }

        internal static void Tick()
        {
            try
            {
                if (!OwnedLoadingChartCredit.IsSupportedBuild()) return;
                var layer = Layer.IfceRef0127;
                if (layer == null)
                {
                    _observedLayer = IntPtr.Zero;
                    _observedPhase = 0;
                    Clear();
                    return;
                }

                int phase = (int)layer.IfceRef0041;
                bool entered = (phase == 1 || phase == 2) &&
                    (_observedLayer != layer.Pointer || _observedPhase == 0 || _observedPhase == 3);
                _observedLayer = layer.Pointer;
                _observedPhase = phase;
                var v = _current;
                if (v != null && (v._owner == null || v._owner != layer || phase < v._phase ||
                    phase > 3 || (phase == 0 && (v._complete || Time.realtimeSinceStartup > v._deadline))))
                {
                    Clear();
                    v = null;
                }
                if (phase != 1 && phase != 2 && phase != 3) return;
                if (v == null && !entered) return;
                // Only sample the boxed scene payload on entry, never during idle or animation updates.
                if (v == null || v._phase == 0)
                {
                    var payload = GameScene.IfceRef0088;
                    var song = payload?.IfceRef0070;
                    if (song == null) { Clear(); return; }
                    var difficulty = payload.IfceRef0071;
                    if (v != null && (song.Id.Value != v._songId || song.BaseName != v._baseName ||
                        difficulty != v._difficulty))
                    {
                        Clear();
                        v = null;
                    }
                    if (v == null && entered)
                    {
                        // Game-owned load. Only a verified official song may supply the credit.
                        Bind(layer, song, difficulty, null);
                        v = _current;
                    }
                }
                if (v == null) return;
                v._phase = phase;
                if (v._credit != null) v._credit.Opacity = layer.illustratorContainer.Opacity;
            }
            catch (Exception error) { Failed(error); }
        }

        internal static void Release(Layer owner)
        {
            if (owner != null && owner.Pointer == _observedLayer)
            {
                _observedLayer = IntPtr.Zero;
                _observedPhase = 0;
            }
            if (_current?._owner == owner) Clear();
        }

        internal static void Clear()
        {
            var v = _current;
            _current = null;
            if (v == null) return;
            for (int i = v._restore.Count - 1; i >= 0; --i)
                try { v._restore[i](); } catch (Exception e) { ChartExtMod.Log.Warning("[Loading] " + e.Message); }
            try
            {
                if (v._root == null) return;
                v._root.SetActive(false);
                UnityEngine.Object.Destroy(v._root);
            }
            catch (Exception e) { ChartExtMod.Log.Warning("[Loading] " + e.Message); }
        }
    }
}
#endif
