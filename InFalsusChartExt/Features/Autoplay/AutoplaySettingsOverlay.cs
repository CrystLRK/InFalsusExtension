using System;
using InFalsusChartExt.CustomSong.Discovery;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InFalsusChartExt
{
    /// <summary>
    /// Session-only Autoplay controls shown while the native gameplay
    /// settings page is open. The overlay is independent of native C2D rows
    /// and therefore does not alter or clone any original settings object.
    /// </summary>
    internal static class AutoplaySettingsOverlay
    {
        private static IntPtr _panelPointer;
        private static Il2Cppifapp.Game.UI.Settings
            .UiSettingGameplayPanel _panel;
        private static GameObject _root;
        private static RuntimeCanvasUi.CanvasButton _none;
        private static RuntimeCanvasUi.CanvasButton _auto;
        private static RuntimeCanvasUi.CanvasButton _engine;
        private static RuntimeCanvasUi.CanvasButton _ground;
        private static RuntimeCanvasUi.CanvasButton _sky;
        private static RuntimeCanvasUi.CanvasButton _storyReplay;
        private static RuntimeCanvasUi.CanvasButton _reload;
        private static Text _reloadStatus;
        private static Text _rangeStatus;
        private static RuntimeCanvasUi.CanvasButton _score, _record, _replays, _rating, _reloadBackground, _practice, _judgments;
        private static PluginConfigEntry<bool> _storyReplayEntry;
        private static PluginConfigCategory _storyReplayCategory;
        private static bool _failed;
        private static bool _visible;
#if LAYER_CANVAS
        private static LayerSettingsInput _surface;
        private static RectTransform _inputPanel;
#else
        private static AutoplaySettingsPointer _nativePointer;
#endif
        private static bool _nativePointerFailed;
        private static RuntimeCanvasUi.CanvasButton[] _pointerButtons;
        private static int _clickFrame = -1;
        private static int _logs;
        private static int _errors;
        private static AutoplayMode _lastMode =
            (AutoplayMode)(-1);
        private static bool _lastGround;
        private static bool _lastSky;
        private static bool _skySwitchBlocked;
        private static bool _lastSkySwitchBlocked;
        private static bool _lastStoryReplay;
        private static Il2CppStr.Strings.Localization _lastLanguage =
            (Il2CppStr.Strings.Localization)(-1);

        internal static bool Visible => _visible;
        internal static Il2Cppifapp.Game.Input.InputReceiver ReplayLibraryInputSource =>
#if LAYER_CANVAS
            _visible ? LayerSettingsInput.CurrentReceiver : null;
#else
            _visible && PageAlive() ? _panel : null;
#endif

        internal static void Attach(
            Il2Cppifapp.Game.UI.Settings
                .UiSettingGameplayPanel panel)
        {
            if (panel is null || panel.Pointer == IntPtr.Zero)
                return;
            if (_panelPointer != panel.Pointer)
                ReleaseNativePointer();
            _panelPointer = panel.Pointer;
            _panel = panel;
            Sync(panel);
        }

        internal static void BindStoryReplay(
            PluginConfigCategory category,
            PluginConfigEntry<bool> entry)
        {
            _storyReplayCategory = category;
            _storyReplayEntry = entry;
            StoryTransitionLaunchRuntime.StoryReplayMode =
                entry?.Value == true;
        }

        internal static void Sync(
            Il2Cppifapp.Game.UI.Settings
                .UiSettingGameplayPanel panel)
        {
            if (_failed)
                return;
            if (panel is null ||
                panel.Pointer == IntPtr.Zero ||
                panel.Pointer != _panelPointer)
                return;
            _panel = panel;
            bool visible = false;
            try
            {
                visible = panel.gameObject is not null &&
                    panel.gameObject.activeInHierarchy;
            }
            catch
            {
            }
            SetVisible(visible);
            if (visible)
                Refresh();
        }

        internal static void Tick()
        {
            if (_failed)
                return;
#if LAYER_CANVAS
            try
            {
                var settings = LayerSettingsInput.Current;
                bool visible = AutoplaySettingsPointer.SupportsCurrentProfile && LayerSettingsInput.Visible(settings);
                if (visible != _visible) SetVisible(visible);
                if (!_visible || _nativePointerFailed) return;
                if (_surface != null && !_surface.IsCurrent) ReleaseNativePointer();
                if (!ReplayLibraryOverlay.OwnsClick)
                {
                    _surface ??= LayerSettingsInput.Create(_pointerButtons, _inputPanel);
                    _surface?.Dispatch();
                }
                else ReleaseNativePointer();
            }
            catch (Exception error)
            {
                ReleaseNativePointer();
                if (!_nativePointerFailed) TryLogError("[ChartExt] LayerCanvas settings: " + error);
                _nativePointerFailed = true;
                return;
            }
#else
            if (_visible && !PageAlive())
            {
                SetVisible(false);
                return;
            }
            if (!_visible)
                return;
            if (AutoplaySettingsPointer.SupportsCurrentProfile)
                HandleNativeClicks();
            else
                HandleClicks();
#endif
            RefreshReload();
            RefreshOptions();
            Refresh();
#if LAYER_CANVAS
            _surface?.RefreshHover();
#endif
        }

        internal static void OnGUI()
        {
            if (!_visible || _root == null || !_root.activeSelf || AutoplaySettingsPointer.SupportsCurrentProfile)
                return;
            Event current = Event.current;
            if (current is null ||
                current.type != EventType.MouseDown ||
                current.button != 0)
                return;
            var point = new Vector2(
                current.mousePosition.x,
                Screen.height - current.mousePosition.y);
            if (TryClick(point))
                current.Use();
        }

        internal static void Hide()
        {
            SetVisible(false);
        }

        internal static void OnApplicationFocus(bool focus)
        {
            if (!focus)
                ReleaseNativePointer();
        }

#if LAYER_CANVAS
        private static void ReleaseNativePointer()
        {
            var previous = _surface;
            _surface = null;
            try { previous?.Dispose(); }
            catch (Exception e) { TryLogError("[Settings] release: " + e.Message); }
        }
#else
        private static void HandleNativeClicks()
        {
            if (_nativePointerFailed)
                return;
            try
            {
                if (_nativePointer != null && !_nativePointer.IsCurrent)
                    ReleaseNativePointer();
                _nativePointer ??= AutoplaySettingsPointer.TryCreate(_panel, _pointerButtons);
                _nativePointer?.RefreshProjection();
                _nativePointer?.Dispatch();
            }
            catch (Exception exception)
            {
                _nativePointerFailed = true;
                ReleaseNativePointer();
                TryLogError("[ChartExt] Autoplay settings input failed: " + exception);
            }
        }

        private static void ReleaseNativePointer()
        {
            var pointer = _nativePointer;
            _nativePointer = null;
            try { pointer?.Dispose(); }
            catch (Exception exception) { TryLogError("[ChartExt] Autoplay settings input release failed: " + exception); }
        }

#endif
        private static void SetVisible(bool visible)
        {
            if (visible)
                Ensure();
            else
            {
                ReleaseNativePointer();
                _nativePointerFailed = false;
            }
            if (_root == null)
            {
                _visible = false;
                _root = null;
                return;
            }
            if (_root.activeSelf != visible)
                _root.SetActive(visible);
            _visible = visible;
        }

        private static void Ensure()
        {
            if (_root != null || _failed)
                return;
            try
            {
                Canvas canvas = RuntimeCanvasUi.CreateCanvas(
                    "IFCE_AutoplaySettings",
                    short.MaxValue - 1);
                _root = canvas.gameObject;
                RectTransform panel = RuntimeCanvasUi.CreatePanel(
                    canvas.transform,
                    new Vector2(370f, 742f),
                    new Vector2(-24f, 0f),
                    new Color(0f, 0f, 0f, 0.84f),
                    new Vector2(1f, 0.5f),
                    new Vector2(1f, 0.5f));
                RuntimeCanvasUi.CreateText(
                    panel,
                    "AUTOPLAY",
                    18,
                    new Vector2(330f, 30f),
                    new Vector2(18f, -12f));
#if LAYER_CANVAS
                _inputPanel = panel;
#endif
                _none = RuntimeCanvasUi.CreateButton(
                    panel,
                    string.Empty,
                    new Vector2(334f, 38f),
                    new Vector2(18f, -54f),
                    () => Choose(AutoplayMode.Off));
                _auto = RuntimeCanvasUi.CreateButton(
                    panel,
                    string.Empty,
                    new Vector2(334f, 38f),
                    new Vector2(18f, -98f),
                    () => Choose(AutoplayMode.Auto));
                _engine = RuntimeCanvasUi.CreateButton(
                    panel,
                    string.Empty,
                    new Vector2(334f, 38f),
                    new Vector2(18f, -142f),
                    () => Choose(AutoplayMode.Engine));
                RuntimeCanvasUi.CreateText(
                    panel,
                    "AUTOPLAY RANGE",
                    18,
                    new Vector2(330f, 30f),
                    new Vector2(18f, -188f));
                _ground = RuntimeCanvasUi.CreateButton(
                    panel,
                    string.Empty,
                    new Vector2(161f, 38f),
                    new Vector2(18f, -216f),
                    ToggleGround);
                _sky = RuntimeCanvasUi.CreateButton(
                    panel,
                    string.Empty,
                    new Vector2(161f, 38f),
                    new Vector2(191f, -216f),
                    ToggleSky);
                _rangeStatus = RuntimeCanvasUi.CreateText(panel, "", 13,
                    new Vector2(330f, 19f), new Vector2(18f, -253f));
                RuntimeCanvasUi.CreateText(
                    panel,
                    "STORY TRANSITION",
                    18,
                    new Vector2(330f, 30f),
                    new Vector2(18f, -274f));
                _storyReplay = RuntimeCanvasUi.CreateButton(
                    panel,
                    string.Empty,
                    new Vector2(334f, 38f),
                    new Vector2(18f, -304f),
                    ToggleStoryReplay);
                _reload = RuntimeCanvasUi.CreateButton(panel,
                    "重载自制谱", new Vector2(334f, 38f), new Vector2(18f, -348f), Reload);
                _reloadStatus = RuntimeCanvasUi.CreateText(panel, "", 15,
                    new Vector2(330f, 64f), new Vector2(18f, -389f));
                _score = RuntimeCanvasUi.CreateButton(panel, "", new Vector2(334f, 38f),
                    new Vector2(18f, -459f), OptionsOverlay.ToggleProjectedScore);
                _record = RuntimeCanvasUi.CreateButton(panel, "", new Vector2(334f, 38f),
                    new Vector2(18f, -503f), OptionsOverlay.ToggleReplayRecording);
                bool rating = OptionsOverlay.CustomRatingEnabled;
                _replays = RuntimeCanvasUi.CreateButton(panel, "本地回放", new Vector2(rating ? 163f : 334f, 38f),
                    new Vector2(18f, -547f), ReplayLibraryOverlay.Open);
                _rating = rating ? RuntimeCanvasUi.CreateButton(panel, "自制 B30", new Vector2(163f, 38f),
                    new Vector2(189f, -547f), ReplayLibraryOverlay.OpenRating) : null;
                _reloadBackground = RuntimeCanvasUi.CreateButton(panel, "重新载入背景贴图", new Vector2(334f, 38f),
                    new Vector2(18f, -591f), BackgroundSkin.Reload);
                _practice = RuntimeCanvasUi.CreateButton(panel, "", new Vector2(334f, 38f),
                    new Vector2(18f, -635f), OptionsOverlay.ToggleDefaultPractice);
                _judgments = RuntimeCanvasUi.CreateButton(panel, "", new Vector2(334f, 38f),
                    new Vector2(18f, -679f), OptionsOverlay.ToggleJudgments);
                _pointerButtons = new[] { _none, _auto, _engine, _ground, _sky, _storyReplay, _reload, _score,
                    _record, _replays, _reloadBackground, _practice, _judgments };
                if (_rating != null)
                {
                    Array.Resize(ref _pointerButtons, _pointerButtons.Length + 1);
                    _pointerButtons[^1] = _rating;
                }
                RefreshReload();
                RefreshOptions();
                Refresh();
                if (_logs++ < 2)
                {
                    ChartExtMod.Log.Msg(
                        "[ChartExt] autoplay settings overlay created");
                }
            }
            catch (Exception exception)
            {
                _failed = true;
                TryLogError(
                    "[ChartExt] autoplay settings overlay failed: " +
                    exception);
            }
        }

        private static void Choose(AutoplayMode mode)
        {
            AutoplayRuntime.Mode = mode;
            _skySwitchBlocked = false;
            Refresh();
        }

        private static void Reload()
        {
            if (CustomLibraryReloadCoordinator.CanCancel) CustomLibraryReloadCoordinator.Cancel();
            else CustomLibraryReloadCoordinator.Start();
            RefreshReload();
        }
        private static void RefreshReload()
        {
            if (_reload?.Label == null || _reloadStatus == null) return;
            bool cancel = CustomLibraryReloadCoordinator.CanCancel;
            bool enabled = cancel || CustomLibraryReloadCoordinator.CanStart(out _);
            _reload.Label.text = cancel ? "取消曲库重载" : "重载自制谱";
            _reload.Label.color = enabled ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1);
            _reloadStatus.text = CustomLibraryReloadCoordinator.IsBusy ? CustomLibraryReloadCoordinator.Status :
                CustomLibraryReloadCoordinator.CanStart(out string reason) ? CustomLibraryReloadCoordinator.Status : reason;
        }

        private static void RefreshOptions()
        {
            if (_reloadBackground == null) return;
            SetOption(_judgments, OptionsOverlay.ShowJudgments ? "实时判定统计：开启" : "实时判定统计：关闭");
            SetOption(_score, StandardScoreHud.Enabled ? "显示可达终局分：开启" : "显示可达终局分：关闭");
            SetOption(_record, ReplayRecordingPreference.Current?.Enabled == true
                ? "自动保存本地回放：开启" : "自动保存本地回放：关闭",
                OptionsOverlay.CanRecordReplay);
            if (_replays.Label != null)
                SetOption(_replays, "本地回放", ReplayLibraryOverlay.CanOpen);
            if (_rating != null) SetOption(_rating, "自制 B30", ReplayLibraryOverlay.CanOpen);
            SetOption(_practice, OptionsOverlay.DefaultPractice ? "默认进入练习：开启" : "默认进入练习：关闭",
                PracticeRuntime.NativeAvailable);
        }

        private static void SetOption(RuntimeCanvasUi.CanvasButton button, string text, bool available = true)
        {
            if (button.Label.text != text)
                button.Label.text = text;
            Color color = available ? Color.white : Color.gray;
            if (button.Label.color != color)
                button.Label.color = color;
        }

        private static void ToggleGround()
        {
            _skySwitchBlocked = !AutoplayRuntime.TryToggleRange(AutoplayRange.Ground);
            Refresh();
        }

        private static void ToggleSky()
        {
            _skySwitchBlocked = !AutoplayRuntime.TryToggleRange(AutoplayRange.Sky);
            Refresh();
        }

        private static void ToggleStoryReplay()
        {
            bool enabled =
                !StoryTransitionLaunchRuntime.StoryReplayMode;
            StoryTransitionLaunchRuntime.StoryReplayMode = enabled;
            if (_storyReplayEntry is not null)
            {
                _storyReplayEntry.Value = enabled;
                _storyReplayCategory?.Save();
            }
            Refresh();
        }

        private static void Refresh()
        {
            if (_root == null ||
                _none is null ||
                _auto is null ||
                _engine is null ||
                _ground is null ||
                _sky is null ||
                _storyReplay is null)
                return;
            Il2CppStr.Strings.Localization language =
                Il2CppStr.Strings.GetCurrentLocalization();
            if (_skySwitchBlocked && !AutoplayRuntime.HasPendingGroundInput)
                _skySwitchBlocked = false;
            if (_lastMode == AutoplayRuntime.Mode &&
                _lastGround == AutoplayRuntime.GroundOnly &&
                _lastSky == AutoplayRuntime.SkyOnly &&
                _lastSkySwitchBlocked == _skySwitchBlocked &&
                _lastStoryReplay ==
                    StoryTransitionLaunchRuntime.StoryReplayMode &&
                _lastLanguage == language)
                return;
            _lastMode = AutoplayRuntime.Mode;
            _lastGround = AutoplayRuntime.GroundOnly;
            _lastSky = AutoplayRuntime.SkyOnly;
            _lastSkySwitchBlocked = _skySwitchBlocked;
            _lastStoryReplay =
                StoryTransitionLaunchRuntime.StoryReplayMode;
            _lastLanguage = language;
            string[] mode = ModeLabels(language);
            _none.Label.text =
                Mark(0, (int)AutoplayRuntime.Mode, mode[0]);
            _auto.Label.text =
                Mark(1, (int)AutoplayRuntime.Mode, mode[1]);
            _engine.Label.text =
                Mark(2, (int)AutoplayRuntime.Mode, mode[2]);
            _ground.Label.text = GroundLabel(
                language,
                AutoplayRuntime.GroundOnly);
            _sky.Label.text = RangeLabel(language, _lastSky, sky: true);
            _ground.Label.color = _skySwitchBlocked ? Color.gray : Color.white;
            _sky.Label.color = _skySwitchBlocked ? Color.gray : Color.white;
            _rangeStatus.text = _skySwitchBlocked ? RangeBlockedLabel(language) : "";
            _storyReplay.Label.text = StoryReplayLabel(
                language,
                StoryTransitionLaunchRuntime.StoryReplayMode);
        }

        private static string Mark(
            int index,
            int selected,
            string text)
        {
            return (index == selected ? "> " : "   ") + text;
        }

        private static void HandleClicks()
        {
            bool clicked = false;
            Vector2 position = default;
            try
            {
                Mouse mouse = Mouse.current;
                if (mouse is not null)
                {
                    clicked =
                        mouse.leftButton.wasPressedThisFrame;
                    position = mouse.position.ReadValue();
                }
            }
            catch
            {
            }
            if (!clicked)
            {
                try
                {
                    clicked =
                        UnityEngine.Input.GetMouseButtonDown(0);
                    position = UnityEngine.Input.mousePosition;
                }
                catch
                {
                }
            }
            if (!clicked)
                return;
            TryClick(position);
        }

        private static bool TryClick(Vector2 position)
        {
            if (_clickFrame == Time.frameCount || ReplayLibraryOverlay.OwnsClick)
                return false;
            if (Contains(_none, position))
            {
                _clickFrame = Time.frameCount;
                Choose(AutoplayMode.Off);
                return true;
            }
            if (Contains(_auto, position))
            {
                _clickFrame = Time.frameCount;
                Choose(AutoplayMode.Auto);
                return true;
            }
            if (Contains(_engine, position))
            {
                _clickFrame = Time.frameCount;
                Choose(AutoplayMode.Engine);
                return true;
            }
            if (Contains(_ground, position))
            {
                _clickFrame = Time.frameCount;
                ToggleGround();
                return true;
            }
            if (Contains(_sky, position))
            {
                _clickFrame = Time.frameCount;
                ToggleSky();
                return true;
            }
            if (Contains(_storyReplay, position))
            {
                _clickFrame = Time.frameCount;
                ToggleStoryReplay();
                return true;
            }
            if (Contains(_reload, position))
            {
                _clickFrame = Time.frameCount;
                Reload();
                return true;
            }
            if (ClickOption(_judgments, position) || ClickOption(_score, position) ||
                ClickOption(_record, position) || ClickOption(_replays, position) || ClickOption(_rating, position) ||
                ClickOption(_reloadBackground, position) || ClickOption(_practice, position))
            {
                RefreshOptions();
                return true;
            }
            return false;
        }

        private static bool ClickOption(RuntimeCanvasUi.CanvasButton button, Vector2 position)
        {
            if (!Contains(button, position)) return false;
            _clickFrame = Time.frameCount;
            button.OnClick();
            return true;
        }

        private static bool PageAlive()
        {
            if (_panel is null)
                return false;
            try
            {
                return _panel.Pointer != IntPtr.Zero &&
                    _panel.gameObject is not null &&
                    _panel.gameObject.activeInHierarchy;
            }
            catch
            {
                return false;
            }
        }

        private static bool Contains(
            RuntimeCanvasUi.CanvasButton button,
            Vector2 screenPoint)
        {
            if (button?.Rect is null)
                return false;
            try
            {
                return RectTransformUtility
                    .RectangleContainsScreenPoint(
                        button.Rect,
                        screenPoint,
                        null);
            }
            catch
            {
                return false;
            }
        }

        private static string[] ModeLabels(
            Il2CppStr.Strings.Localization localization)
        {
            switch (localization)
            {
                case Il2CppStr.Strings.Localization.ChineseSC:
                    return new[] { "无", "自动游玩", "轮椅模式" };
                case Il2CppStr.Strings.Localization.ChineseTC:
                    return new[] { "無", "自動遊玩", "輪椅模式" };
                case Il2CppStr.Strings.Localization.Japanese:
                    return new[] { "なし", "自動", "エンジン" };
                default:
                    return new[] { "NONE", "AUTO", "ENGINE" };
            }
        }

        private static string GroundLabel(
            Il2CppStr.Strings.Localization localization,
            bool enabled) => RangeLabel(localization, enabled, sky: false);

        private static string RangeLabel(
            Il2CppStr.Strings.Localization localization,
            bool enabled, bool sky)
        {
            return localization switch
            {
                Il2CppStr.Strings.Localization.ChineseSC =>
                    (sky ? "仅天空：" : "仅地面：") + (enabled ? "开启" : "关闭"),
                Il2CppStr.Strings.Localization.ChineseTC =>
                    (sky ? "僅天空：" : "僅地面：") + (enabled ? "開啟" : "關閉"),
                Il2CppStr.Strings.Localization.Japanese =>
                    (sky ? "空中のみ：" : "地上のみ：") + (enabled ? "オン" : "オフ"),
                _ => (sky ? "SKY ONLY: " : "GROUND ONLY: ") + (enabled ? "ON" : "OFF"),
            };
        }

        private static string RangeBlockedLabel(Il2CppStr.Strings.Localization language) =>
            language switch
            {
                Il2CppStr.Strings.Localization.ChineseSC => "地面长按结束后重试",
                Il2CppStr.Strings.Localization.ChineseTC => "地面長按結束後重試",
                Il2CppStr.Strings.Localization.Japanese => "地上入力終了後に再試行",
                _ => "Retry after the ground hold ends",
            };

        private static string StoryReplayLabel(
            Il2CppStr.Strings.Localization localization,
            bool enabled)
        {
            switch (localization)
            {
                case Il2CppStr.Strings.Localization.ChineseSC:
                    return enabled
                        ? "剧情过场重演：开启"
                        : "剧情过场重演：关闭";
                case Il2CppStr.Strings.Localization.ChineseTC:
                    return enabled
                        ? "劇情過場重演：開啟"
                        : "劇情過場重演：關閉";
                case Il2CppStr.Strings.Localization.Japanese:
                    return enabled
                        ? "ストーリー演出：オン"
                        : "ストーリー演出：オフ";
                default:
                    return enabled
                        ? "STORY TRANSITION: ON"
                        : "STORY TRANSITION: OFF";
            }
        }

        private static void TryLogError(string message)
        {
            if (_errors++ >= 3)
                return;
            try
            {
                ChartExtMod.Log.Error(message);
            }
            catch
            {
            }
        }
    }
}
