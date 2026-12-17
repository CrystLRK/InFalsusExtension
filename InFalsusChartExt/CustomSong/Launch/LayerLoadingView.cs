#if LAYER_CANVAS
using System;
using System.Collections.Generic;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
using ifapp.Game.Data;
using Lowiro.LayerCanvas;
using Str;
using UnityEngine;
using Layer = ifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;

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
        private long _id;
        private int _phase;
        private bool _complete;
        private readonly float _deadline = Time.realtimeSinceStartup + 60f;

        private LayerLoadingView(Layer owner) => _owner = owner;

        internal static void Bind(Layer owner, SongInfo song, ChartDifficultyFlag difficulty, string special)
        {
            if (owner == null || song == null || !OwnedLoadingChartCredit.IsSupportedBuild()) return;
            var view = _current = new LayerLoadingView(owner);
            int language = ExtensionLocalization.CurrentLanguage;
            string author;
            if (CustomSongRuntime.TryGetSongByRuntimeId(song.Id.Value, out var data))
            {
                if (data.BaseName != song.BaseName) { Clear(); return; }
                foreach (var chart in data.Charts)
                    if (chart.Difficulty == difficulty && chart.Slot == SpecialLevelRuntime.SlotOf(difficulty))
                    { view._chart = chart; break; }
                if (view._chart == null || !CustomSongRuntime.TryGetValidatedChart(view._chart, out _)) { Clear(); return; }
                author = view._chart.ChartDesigner(language);
                view.Difficulty(view._chart.Appearance, special);
                view.Font(owner.songTitle, Strings.GetDynamic(DynamicStringTypeFlags.SongTitle, song.Id).CreateString());
                view.Font(owner.artist, Strings.GetDynamic(DynamicStringTypeFlags.SongArtist, song.Id).CreateString());
                view.Font(owner.illustratorName, Strings.GetDynamic(DynamicStringTypeFlags.JacketIllustratorName, song.Id).CreateString());
            }
            else
            {
                var original = OwnedLoadingChartCredit.FindOfficialSong(song);
                if (original == null) { Clear(); return; }
                author = OwnedLoadingChartCredit.ReadOfficialAuthor(original, difficulty);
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

        internal static void Associate(Layer owner, CustomChartLaunchRequest request)
        {
            var v = _current;
            if (v != null && v._owner == owner && ReferenceEquals(v._chart, request.Chart)) v._id = request.Id;
        }

        internal static void Finish(long id, bool abort)
        {
            if (id == 0 || _current?._id != id) return;
            if (abort) Clear();
            else _current._complete = true;
        }

        internal static void Tick()
        {
            var v = _current;
            if (v == null) return;
            try
            {
                if (v._owner == null || v._owner != Layer.IfceRef0127) { Clear(); return; }
                int phase = (int)v._owner.IfceRef0041;
                if (phase < v._phase || phase > 3 ||
                    (phase == 0 && (v._complete || Time.realtimeSinceStartup > v._deadline)))
                { Clear(); return; }
                v._phase = phase;
                if (v._credit != null) v._credit.Opacity = v._owner.illustratorContainer.Opacity;
            }
            catch (Exception e) { Clear(); ChartExtMod.Log.Warning("[Loading] " + e.Message); }
        }

        internal static void Release(Layer owner)
        {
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
