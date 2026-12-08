using System;
using InFalsusChartExt.CustomSong.Lifecycle;
using UnityEngine;
using UnityEngine.UI;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
using Il2CppStr;
#elif BEPINEX
using ifapp.Game.Scenes;
using Str;
#endif

namespace InFalsusChartExt
{
    // A custom replay visit returns input to the original difficulty and Play controls.
    internal sealed class OwnedCustomRehearsalSelection : IDisposable
    {
        internal const float BannerSeconds = 0.65f;
        private readonly SongSelectScene _source;
        private readonly ushort _song;
        private readonly long _generation;
        private readonly int _handle;
        private readonly float _showUntil;
        private GameObject _display;
        private Image _accent;

        internal OwnedCustomRehearsalSelection(SongSelectScene source, ushort song, long generation,
            string title, bool showNormalBanner)
        {
            _source = source;
            _song = song;
            _generation = generation;
            _handle = source.gameObject.scene.handle;
            _showUntil = Time.unscaledTime + BannerSeconds;
            try
            {
                var canvas = RuntimeCanvasUi.CreateCanvas("IFCE Custom Replay Difficulty", short.MaxValue - 2);
                _display = canvas.gameObject;
                var strip = RuntimeCanvasUi.CreatePanel(canvas.transform, new Vector2(680f, 76f),
                    new Vector2(0f, -36f), new Color(0.03f, 0.10f, 0.13f, 0.92f),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
                _accent = strip.GetComponent<Image>();
                _accent.raycastTarget = false;
                var caption = RuntimeCanvasUi.CreateText(strip, title, 17,
                    new Vector2(652f, 29f), new Vector2(14f, -7f), TextAnchor.MiddleCenter);
                caption.resizeTextForBestFit = true;
                RuntimeCanvasUi.CreateText(strip, Instruction(), 15, new Vector2(652f, 26f),
                    new Vector2(14f, -37f), TextAnchor.MiddleCenter);
                Ready = !showNormalBanner;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal bool IsCurrent(SongSelectScene source, ushort song) =>
            StoryTransitionLaunchRuntime.StoryReplayMode &&
            _source != null && _source == source && _song == song &&
            _generation == CustomSongRuntime.ValidatedGeneration && _source._sr.Value == _song &&
            _source.gameObject.activeInHierarchy && _source.gameObject.scene.handle == _handle;

        internal bool Ready { get; private set; }

        internal bool Tick()
        {
            if (!IsCurrent(_source, _song)) return false;
            if (Ready) return true;
            float progress = Mathf.Clamp01(1f - (_showUntil - Time.unscaledTime) / BannerSeconds);
            _accent.color = Color.Lerp(new Color(0.02f, 0.52f, 0.67f, 0.98f),
                new Color(0.03f, 0.10f, 0.13f, 0.92f), progress);
            Ready = progress >= 1f;
            return true;
        }

        public void Dispose()
        {
            if (_display != null)
            {
                _display.SetActive(false);
                UnityEngine.Object.Destroy(_display);
            }
            _display = null;
        }

        private static string Instruction() => Strings.GetCurrentLocalization() switch
        {
            Strings.Localization.ChineseSC => "选择难度后按开始",
            Strings.Localization.ChineseTC => "選擇難度後按開始",
            Strings.Localization.Japanese => "難易度を選んでプレイ",
            _ => "Choose a difficulty, then press Play",
        };
    }
}
