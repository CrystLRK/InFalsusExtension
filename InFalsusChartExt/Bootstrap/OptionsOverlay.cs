// Plugin-owned runtime options and preferences.
using System;
using InFalsusChartExt.CustomSong.Scores;
using UnityEngine;

namespace InFalsusChartExt
{
    // Configures extension-owned preferences shown in the gameplay settings page.
    internal static class OptionsOverlay
    {
        private static bool _initialized;
        private static PluginConfigCategory _category;
        private static PluginConfigEntry<bool> _autoplaySaveScoresEntry;
        private static PluginConfigEntry<bool> _backgroundEntry;
        private static PluginConfigEntry<bool> _hideGroupColorDebugEntry;
        private static PluginConfigEntry<bool> _skyMergeAuthoredEntry;
        private static PluginConfigEntry<bool> _skySharedBranchJudgementEntry;
        private static PluginConfigEntry<float> _skyOverlapHitPaddingEntry;
        private static PluginConfigEntry<bool> _negativeSpeedEntry;
        private static PluginConfigEntry<bool> _hideNoInputBracketsEntry;
        private static PluginConfigEntry<bool> _storyReplayEntry;
        private static PluginConfigEntry<bool> _projectedScoreEntry;
        private static int _errors;

        internal static void Init()
        {
            if (_initialized) return;
            _initialized = true;
            try
            {
                _category = ChartExtMod.Config.Category(
                    "InFalsusChartExt", "InFalsus Chart Ext");
                _autoplaySaveScoresEntry = _category.Bind(
                    "AutoplaySaveScores", false,
                    "Autoplay 保存成绩",
                    "默认关闭：AUTOPLAY 对局不写原生/自制谱最佳成绩。"
                    + "开启后按普通对局写入成绩。修改后需重启游戏。");
                _backgroundEntry = _category.Bind("CustomBackground", true,
                    "自定义谱面背景", "使用谱面同级 background.png / <谱名>.background.png");
                _hideGroupColorDebugEntry = _category.Bind(
                    "HideGroupSkyColorDebug", false,
                    "Hidegroup SkyArea 蓝色调试",
                    "默认关闭：hidegroup 正常隐藏 SkyArea。开启并重启游戏后保留 SkyArea 并染蓝；仅用于调试。");
                _skyMergeAuthoredEntry = _category.Bind(
                    "SkyBlockMergeAcrossAuthoredGroups", true,
                    "SkyArea 跨 authored group 几何合并",
                    "关闭并重启后普通 SkyArea 恢复原版 authored group 逻辑。");
                _skySharedBranchJudgementEntry = _category.Bind(
                    "SkyBlockSharedBranchJudgement", true,
                    "普通 SkyArea 分叉共享判定",
                    "关闭并重启后分叉成员恢复原版逐成员判定。");
                _skyOverlapHitPaddingEntry = _category.Bind(
                    "SkyAreaOverlapHitPadding", 0.1f,
                    "重叠 SkyArea 判定扩展",
                    "同一判定层内空间重叠时，每侧额外扩大的归一化范围；"
                    + "仅影响判定，不影响渲染。修改后需重启游戏。");
                _negativeSpeedEntry = _category.Bind(
                    "EnableNegativeSpeedModify", true,
                    "负流速 Hold/SkyArea 反向视觉",
                    "默认开启：负流速下 Hold/SkyArea 从判定线近侧出现，"
                    + "判定中固定在判定线并收缩。关闭并重启后恢复原版"
                    + "（原版负速 Hold 会抛异常）。");
                _hideNoInputBracketsEntry = _category.Bind(
                    "HideNoInputBrackets", true,
                    "隐藏 noinput/noclip SkyArea 方括号",
                    "默认开启：noinput / noclip 的 SkyArea 不显示入口"
                    + "方括号；条带本体、端帽、影子与判定不变。");
                _storyReplayEntry = _category.Bind(
                    "StoryReplayMode", false,
                    "原版挑战过场重演",
                    "在游戏“音符设定”页控制；默认关闭。开启后可在"
                    + "最近一次原版挑战后重演其视频转场。");
                DisplayModeRuntime.Initialize(_category);
                AutoplaySettingsOverlay.BindStoryReplay(
                    _category,
                    _storyReplayEntry);
                AutoplayScoreGuard.SuppressScores =
                    !_autoplaySaveScoresEntry.Value;
                // AUTO / GROUND ONLY are session-only. A previous session
                // must never auto-enable them on the next launch.
                AutoplayRuntime.Mode = AutoplayMode.Off;
                BackgroundSkin.Enabled = _backgroundEntry.Value;
                HideGroupSkyColorRuntime.DebugColorEnabled =
                    _hideGroupColorDebugEntry.Value;
                SkyBlockPolicy.MergeAcrossAuthoredGroups =
                    _skyMergeAuthoredEntry.Value;
                SkyBlockPolicy.EnableSharedBranchJudgement =
                    _skySharedBranchJudgementEntry.Value;
                SkyBlockPolicy.OverlapHitPadding = Math.Max(
                    0f,
                    Math.Min(0.5f, _skyOverlapHitPaddingEntry.Value));
                NegativeSpeedVisualRuntime.Enabled =
                    _negativeSpeedEntry.Value;
                TimingNoInputSkyVisualRuntime.HideBrackets =
                    _hideNoInputBracketsEntry.Value;
                _projectedScoreEntry = _category.Bind(
                    "ShowProjectedScore", false, "显示可达终局分",
                    "普通自由游玩时，在原分下方显示剩余判定全为 Shiny 可达的终局分。");
                StandardScoreHud.Enabled = _projectedScoreEntry.Value;
                ReplayRecordingPreference.Bind(_category);
                ReplayOrdinaryGroundRecording.Register();
                ReplayLibraryOverlay.BindLauncher(ReplayPrivateChartWatch.Instance);
            }
            catch (Exception e)
            {
                if (_errors < 5) { _errors++; ChartExtMod.Log.Error("[ChartExt] options init failed: " + e); }
            }
        }

        internal static bool CanRecordReplay =>
            ReplayPlayerCapture.Available && ReplayRecordingPreference.Current != null;

        internal static void ToggleBackground()
        {
            if (_backgroundEntry == null) return;
            bool enabled = !BackgroundSkin.Enabled;
            BackgroundSkin.SetEnabled(enabled);
            _backgroundEntry.Value = enabled;
            _category.Save();
        }

        internal static void ToggleProjectedScore()
        {
            if (_projectedScoreEntry == null) return;
            bool enabled = !StandardScoreHud.Enabled;
            StandardScoreHud.Enabled = enabled;
            _projectedScoreEntry.Value = enabled;
            _category.Save();
        }

        internal static void ToggleReplayRecording()
        {
            if (!CanRecordReplay) return;
            var preference = ReplayRecordingPreference.Current;
            bool enabled = !preference.Enabled;
            if (!enabled) ReplayPlayerCapture.Stop();
            preference.Save(enabled);
        }

        internal static void Tick()
        {
            Init();
            ReplayPlayerCapture.Tick();
            ReplayLibraryOverlay.Tick(AutoplaySettingsOverlay.Visible);
        }

        internal static void OnGUI()
        {
            if (!AutoplaySettingsOverlay.Visible || !ReplayLibraryOverlay.IsOpen) return;
            int depth = GUI.depth;
            try
            {
                GUI.depth = -900;
                ReplayLibraryOverlay.Draw();
            }
            catch (Exception error)
            {
                if (_errors++ < 5) ChartExtMod.Log.Error("[Replay] " + error.Message);
            }
            finally { GUI.depth = depth; }
        }
    }
}
