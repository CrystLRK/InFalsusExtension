using System;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>
    /// Latches per-run Autoplay score suppression and owns the result-page
    /// marker. Save interception is installed separately in Harmony patches.
    /// </summary>
    internal static class AutoplayScoreGuard
    {
        private static bool _usedThisChart;
        private static bool _freezeActive;
        private static bool _resultSuppression;
        private static bool _showResultMarker;
        private static string _resultLabel = "AUTOPLAY";
        private static bool _guardUnavailable;
        private static float _guardWarningUntil;
        private static GUIStyle _markerStyle;
        private static GUIStyle _warningStyle;
        private static int _errors;

        internal static bool UsedAutoplayThisChart { get; private set; }

        internal static bool SuppressScores { get; set; } = true;

        internal static bool FreezeActive =>
            _freezeActive;

        internal static bool ShouldSuppressResults =>
            (_usedThisChart || _resultSuppression) &&
            SuppressScores;

        internal static bool ResultScreenSuppression =>
            _resultSuppression && SuppressScores;

        internal static string ResultLabel => _resultLabel;

        /// <summary>
        /// Clears an unfinished previous run when a new gameplay chart starts.
        /// ResultsScene owns the normal end-of-run transition; using the chart
        /// boundary avoids mistaking a transient scene transition for a result
        /// screen while still preventing state leakage into the next chart.
        /// </summary>
        internal static void BeginChartSession()
        {
            UsedAutoplayThisChart = false;
            if (_usedThisChart || _freezeActive)
            {
                try
                {
                    ChartExtMod.Log.Warning(
                        "[ChartExt] discarded unfinished autoplay score " +
                        "guard state at the next chart boundary");
                }
                catch
                {
                }
            }
            _usedThisChart = false;
            _freezeActive = false;
            _resultSuppression = false;
            _showResultMarker = false;
            _resultLabel = "AUTOPLAY";
        }

        /// <summary>
        /// Returns false when score suppression was requested but cannot be
        /// established. Before a GameScene exists the caller should keep
        /// waiting; once it exists, failure must disable Autoplay.
        /// </summary>
        internal static bool EnsureRunGuard()
        {
            if (PracticeRuntime.OwnsNativeGame)
                return PracticeRuntime.PracticeAutoplayActive;
            if (!SuppressScores)
                return true;
            if (!BuildProfile.Supports(
                    NativeCapability.AutoplayScoreGuard))
            {
                MarkGuardUnavailable(
                    "score guard capability is disabled");
                return false;
            }
            if (_usedThisChart)
                return true;
            try
            {
                IfceRef0010.IfceRef0026 judge =
                    Il2Cppifapp.Game.Scenes.GameScene.IfceRef0224;
                if (judge == null ||
                    judge.Pointer == IntPtr.Zero)
                    return true;
                if (!AutoplayResultsUpdateNativePatch.Install())
                {
                    MarkGuardUnavailable(
                        "native results detour could not be installed");
                    return false;
                }
                _guardUnavailable = false;
                return true;
            }
            catch (Exception exception)
            {
                LogError(exception);
                MarkGuardUnavailable(exception.Message);
                return false;
            }
        }

        /// <summary>
        /// Only an actual simulated note or SkyArea contact marks the run as
        /// an Autoplay run. Opening the switch alone must not freeze scores.
        /// </summary>
        internal static void MarkUsed()
        {
            if (PracticeRuntime.OwnsNativeGame)
                return;
            UsedAutoplayThisChart = true;
            if (_usedThisChart)
                return;
            if (!SuppressScores)
                return;
            _usedThisChart = true;
            _freezeActive = true;
            _resultLabel = BuildResultLabel();
            ChartExtMod.Log.Msg(
                "[ChartExt] autoplay score suppression latched " +
                "after the first simulated input");
        }

        private static string BuildResultLabel()
        {
            string mode =
                AutoplayRuntime.Mode == AutoplayMode.Engine
                    ? "ENGINE"
                    : "AUTO";
            if (AutoplayRuntime.GroundOnly)
                return $"AUTOPLAY ({mode} / GROUND ONLY)";
            return AutoplayRuntime.SkyOnly
                ? $"AUTOPLAY ({mode} / SKY ONLY)"
                : $"AUTOPLAY ({mode})";
        }

        internal static void CompleteResultsStart()
        {
            if (_usedThisChart && SuppressScores)
            {
                _resultSuppression = true;
                _showResultMarker = true;
                ChartExtMod.Log.Msg(
                    "[ChartExt] autoplay result marker enabled");
            }
            _freezeActive = false;
            _usedThisChart = false;
        }

        internal static void BeginResultsStart()
        {
            if (_usedThisChart && SuppressScores)
                _resultSuppression = true;
        }

        internal static void OnSceneUnloaded()
        {
            _showResultMarker = false;
            _resultSuppression = false;
        }

#if LAYER_CANVAS
        private static Canvas _marker;
        private static readonly PlaybackNotice GuardNotice = new("IFCE.ScoreWarning", 70);

        internal static void TickMarker()
        {
            GuardNotice.Tick();
            if (!_showResultMarker)
            {
                ClearMarker();
                return;
            }
            if (_marker != null) return;
            try
            {
                _marker = RuntimeCanvasUi.CreateCanvas("IFCE.ResultMode", 31999);
                _marker.GetComponent<CanvasGroup>().blocksRaycasts = false;
                var label = RuntimeCanvasUi.CreateText(_marker.transform, _resultLabel, 30,
                    new Vector2(520, 50), Vector2.zero, TextAnchor.UpperRight);
                var rect = label.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
                rect.anchoredPosition = new Vector2(-24, -18);
                label.color = new Color(1f, .86f, .25f, 1f);
                label.raycastTarget = false;
            }
            catch (Exception e)
            {
                _showResultMarker = false;
                ClearMarker();
                LogError(e);
            }
        }

        private static void ClearMarker()
        {
            if (ReferenceEquals(_marker, null)) return;
            var canvas = _marker;
            _marker = null;
            if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject);
        }

        internal static void ClearView() { ClearMarker(); GuardNotice.Clear(); }
#else
        internal static void OnGUI()
        {
            try
            {
                if (_showResultMarker)
                {
                    if (_markerStyle == null)
                    {
                        _markerStyle = new GUIStyle
                        {
                            alignment = TextAnchor.UpperRight,
                            fontSize = 30,
                            fontStyle = FontStyle.Bold,
                        };
                        _markerStyle.normal.textColor =
                            new Color(1f, 0.86f, 0.25f, 1f);
                    }
                    const float markerWidth = 520f;
                    GUI.Label(
                        new Rect(
                            Math.Max(0f, Screen.width - markerWidth - 24f),
                            18f,
                            markerWidth,
                            50f),
                        _resultLabel,
                        _markerStyle);
                }
                if (_guardUnavailable &&
                    Time.realtimeSinceStartup <
                    _guardWarningUntil)
                {
                    if (_warningStyle == null)
                    {
                        _warningStyle = new GUIStyle
                        {
                            alignment = TextAnchor.UpperCenter,
                            fontSize = 22,
                            fontStyle = FontStyle.Bold,
                        };
                        _warningStyle.normal.textColor =
                            new Color(1f, 0.42f, 0.42f, 1f);
                    }
                    GUI.Label(
                        new Rect(
                            Math.Max(20f, Screen.width * 0.1f),
                            70f,
                            Screen.width * 0.8f,
                            52f),
                        "AUTOPLAY DISABLED: SCORE GUARD UNAVAILABLE",
                        _warningStyle);
                }
            }
            catch (Exception exception)
            {
                LogError(exception);
            }
        }

#endif
        private static void MarkGuardUnavailable(string reason)
        {
            _usedThisChart = true;
            _freezeActive = true;
            if (!_guardUnavailable)
            {
                ChartExtMod.Log.Error(
                    "[ChartExt] autoplay disabled because score " +
                    "suppression is unavailable: " + reason);
            }
            _guardUnavailable = true;
#if LAYER_CANVAS
            GuardNotice.Report("AUTOPLAY DISABLED: SCORE GUARD UNAVAILABLE", 8f);
#endif
            _guardWarningUntil =
                Time.realtimeSinceStartup + 8f;
        }

        private static void LogError(Exception exception)
        {
            if (_errors++ >= 5)
                return;
            try
            {
                ChartExtMod.Log.Error(
                    "[ChartExt] autoplay score guard failed: " +
                    exception);
            }
            catch
            {
            }
        }
    }
}
