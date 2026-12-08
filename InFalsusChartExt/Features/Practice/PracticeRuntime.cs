using System;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>Exposes practice from the actual active song selector.</summary>
    internal static class PracticeRuntime
    {
        private static IIndependentChartVisit _visit;
        private static SongSelectScene _offered;
        private static float _nextOfferRefresh;
        private static string _notice;
        private static float _noticeExpiry;
        private static int _abandonedControl;

        internal static void Tick()
        {
            try
            {
                if (_visit != null)
                {
                    if (!_visit.Tick())
                        Close();
                    return;
                }

                float now = Time.unscaledTime;
                if (now < _nextOfferRefresh)
                    return;
                _nextOfferRefresh = now + .15f;
                var selection = PracticeSelectionLease.CurrentSelection();
                _offered = PracticeCustomSelection.CanOffer(selection) || PracticeOfficialSelection.CanOffer(selection)
                    ? selection
                    : null;
            }
            catch (Exception failure)
            {
                HandleFailure(failure);
            }
        }

        internal static void OnGUI()
        {
            if (_abandonedControl != 0 && GUIUtility.hotControl == _abandonedControl)
                GUIUtility.hotControl = 0;
            _abandonedControl = 0;
            if (_visit == null && (_offered == null || !Application.isFocused))
                return;

            int previousDepth = GUI.depth;
            try
            {
                GUI.depth = -1350;
                if (_visit != null)
                {
                    if (!_visit.Draw())
                        Close();
                    return;
                }
                float y = Mathf.Max(0, Screen.height - 126);
                if (GUI.Button(new Rect(Screen.width - 156, y, 134, 35), "Practice"))
                    Open(_offered);
                if (_notice != null && Time.unscaledTime < _noticeExpiry)
                    GUI.Box(new Rect(Screen.width - 395, y - 51, 373, 44), _notice);
            }
            catch (Exception failure)
            {
                HandleFailure(failure);
            }
            finally
            {
                GUI.depth = previousDepth;
            }
        }

        private static void Open(SongSelectScene selection)
        {
            if (_visit != null)
                return;
            PracticeOfficialSelection official = null;
            if (!PracticeCustomSelection.TryCapture(selection, out var custom) &&
                !PracticeOfficialSelection.TryCapture(selection, out official))
                return;
            var input = PracticeDeviceInput.TryCreate();
            if (input == null)
            {
                Notice("The lane key configuration is unavailable.");
                return;
            }
            IIndependentChartVisit Create(PracticeSelectionLease lease, PracticeChartRun run, IntPtr system) =>
                new PracticeVisit(lease, run, input, system);

            string error;
            if (custom != null)
            {
                if (!TryOpenSelectedChart(custom, Create, out error))
                    Notice(error);
            }
            else if (!official.TryPrepare(out var source))
            {
                Notice("The selected game chart or its song audio is unavailable.");
            }
            else if (!TryOpenPreparedChart(official.SourceScene, source, Create, out error))
                Notice(error);
        }

        // A replay launcher may use this after matching its target in TryPrepare.
        // The visit factory is only called with a fresh source, chart and private
        // input lease. Its return value owns them; a null result leaves them here.
        internal static bool TryOpenSelectedChart(PracticeCustomSelection capture,
            Func<PracticeSelectionLease, PracticeChartRun, IntPtr, IIndependentChartVisit> create,
            out string error)
        {
            if (_visit != null)
            {
                error = "An independent chart is already open.";
                return false;
            }
            if (capture == null || !capture.TryPrepare(out var source))
            {
                error = "The selected chart is no longer available.";
                return false;
            }
            return TryOpenPreparedChart(capture.SourceScene, source, create, out error);
        }

        private static bool TryOpenPreparedChart(SongSelectScene selection, PracticeChartSource source,
            Func<PracticeSelectionLease, PracticeChartRun, IntPtr, IIndependentChartVisit> create,
            out string error)
        {
            PracticeChartRun run = null;
            PracticeSelectionLease lease = null;
            try
            {
                ArgumentNullException.ThrowIfNull(create);
                IntPtr system = Il2Cpp_J._IF._ZSA.handle;
                if (system == IntPtr.Zero)
                {
                    error = "The audio system is still loading.";
                    return false;
                }
                if (!PracticeChartRun.TryOpen(source, system, out run, out error))
                {
                    error ??= "Could not open chart audio.";
                    return false;
                }
                source = null;
                lease = PracticeSelectionLease.Take(selection);
                if (lease == null)
                {
                    error = "The song selector lost input ownership.";
                    return false;
                }
                var visit = create(lease, run, system);
                if (visit == null)
                {
                    error = "The independent chart could not start.";
                    return false;
                }
                _visit = visit;
                run = null;
                lease = null;
                _offered = null;
                _notice = null;
                return true;
            }
            finally
            {
                try
                {
                    run?.Dispose();
                    source?.Dispose();
                }
                finally
                {
                    lease?.Dispose();
                }
            }
        }

        internal static void OnApplicationFocus(bool focus)
        {
            if (focus)
                return;
            try
            {
                _visit?.OnFocusLost();
            }
            catch (Exception failure)
            {
                HandleFailure(failure);
            }
        }

        internal static void Close()
        {
            var visit = _visit;
            _visit = null;
            _offered = null;
            _nextOfferRefresh = 0;
            if (visit == null)
                return;
            try
            {
                _abandonedControl = visit.CancelPointer();
                visit.Dispose();
            }
            catch (Exception failure)
            {
                ChartExtMod.Log.Warning("[Practice] Release failed: " + failure.Message);
            }
        }

        private static void Notice(string message)
        {
            _notice = message;
            _noticeExpiry = Time.unscaledTime + 4f;
        }

        private static void HandleFailure(Exception failure)
        {
            Close();
            _nextOfferRefresh = Time.unscaledTime + 4f;
            ChartExtMod.Log.Warning("[Practice] " + failure.Message);
            Notice("Practice closed. See the extension log for details.");
        }
    }
}
