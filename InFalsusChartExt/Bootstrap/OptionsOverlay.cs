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
        private static PluginConfigEntry<bool> _hideGroupColorDebugEntry;
        private static PluginConfigEntry<bool> _skyMergeAuthoredEntry;
        private static PluginConfigEntry<bool> _skySharedBranchJudgementEntry;
        private static PluginConfigEntry<float> _skyOverlapHitPaddingEntry;
        private static PluginConfigEntry<bool> _negativeSpeedEntry;
        private static PluginConfigEntry<bool> _hideNoInputBracketsEntry;
        private static PluginConfigEntry<bool> _storyReplayEntry;
        private static PluginConfigEntry<bool> _projectedScoreEntry;
        private static PluginConfigEntry<bool> _judgments;
        internal static bool CustomRatingEnabled { get; private set; }
        internal static bool ShowJudgments => _judgments?.Value == true;

        internal static void ToggleJudgments()
        {
            if (_judgments == null) return;
            _judgments.Value = !_judgments.Value;
            _category.Save();
        }
        private static PluginConfigEntry<bool> _defaultPracticeEntry, _practiceScrollEntry;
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
                    "HideNoInputBrackets", false,
                    "隐藏 noinput/noclip SkyArea 方括号",
                    "默认关闭：开启后 noinput / noclip 的 SkyArea 不显示入口"
                    + "方括号；条带本体、端帽、影子与判定不变。", importLegacy: false);
                MigrateBrackets();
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
                    "自由游玩和练习时，原分数位置显示剩余判定全为 Shiny 可达的终局分。");
                StandardScoreHud.Enabled = _projectedScoreEntry.Value;
                _judgments = _category.Bind("ShowJudgmentDetails", false, "实时判定统计",
                    "在普通游玩和练习左侧显示判定数量和早晚分布。");
                ReplayRecordingPreference.Bind(_category);
                _defaultPracticeEntry = _category.Bind("DefaultPractice", false, "默认进入练习模式",
                    "普通选曲开始时先显示练习菜单。");
                _practiceScrollEntry = _category.Bind("PracticeKeepScrollSpeed", true, "练习保持流速",
                    "练习倍速时保持音符移动速度，调整显示间距。");
                ReplayOrdinaryGroundRecording.Register();
                ReplayLibraryOverlay.BindLauncher(ReplayPrivateChartWatch.Instance);
                CustomRatingEnabled = _category.Bind("EnableCustomRating", false,
                    "启用自制谱评级", "仅收录有定数的自制谱正常手打完局。关闭时保留已有记录，重启生效。").Value;
            }
            catch (Exception e)
            {
                if (_errors < 5) { _errors++; ChartExtMod.Log.Error("[ChartExt] options init failed: " + e); }
            }
        }

        private static void MigrateBrackets()
        {
            // BepInEx can import Melon preferences. Never inherit the other loader's receipt.
#if MELONLOADER
            const string key = "BracketsDefaultV1Melon";
#else
            const string key = "BracketsDefaultV1BepInEx";
#endif
            PluginConfigEntry<bool> done = null;
            try
            {
                done = _category.Bind(key, false, "已应用方括号默认值", "自动记录首次更新，之后保留手动选择。", importLegacy: false);
                if (done.Value) return;
                _hideNoInputBracketsEntry.Value = false;
                _category.Save();
                done.Value = true;
                _category.Save();
            }
            catch (Exception error)
            {
                try { if (done != null) done.Value = false; } catch { }
                ChartExtMod.Log.Warning("[ChartExt] bracket settings migration pending: " + error.Message);
            }
        }

        internal static bool CanRecordReplay =>
            ReplayPlayerCapture.Available && ReplayRecordingPreference.Current != null;

        internal static bool PracticeKeepScrollSpeed => _practiceScrollEntry?.Value ?? true;

        internal static void TogglePracticeScroll()
        {
            if (_practiceScrollEntry == null) return;
            _practiceScrollEntry.Value = !_practiceScrollEntry.Value;
            _category.Save();
        }

        internal static bool DefaultPractice => _defaultPracticeEntry?.Value == true;

        internal static void ToggleDefaultPractice()
        {
            if (_defaultPracticeEntry == null || !PracticeRuntime.NativeAvailable)
                return;
            _defaultPracticeEntry.Value = !_defaultPracticeEntry.Value;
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

    }
}
