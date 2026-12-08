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
        private static PracticeVisit _visit;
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
                _offered = PracticeCustomSelection.CanOffer(selection) ? selection : null;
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
            if (_visit != null || !PracticeCustomSelection.TryCapture(selection, out var capture))
                return;
            IntPtr system = Il2Cpp_J._IF._ZSA.handle;
            if (system == IntPtr.Zero)
            {
                Notice("The audio system is still loading.");
                return;
            }
            var input = PracticeDeviceInput.TryCreate();
            if (input == null || !capture.TryPrepare(out var source))
            {
                Notice("Practice data for this difficulty is unavailable.");
                return;
            }

            PracticeChartRun run = null;
            PracticeSelectionLease lease = null;
            try
            {
                if (!PracticeChartRun.TryOpen(source, system, out run, out string error))
                {
                    Notice(error ?? "Could not open practice audio.");
                    return;
                }
                source = null;
                lease = PracticeSelectionLease.Take(selection);
                if (lease == null)
                    return;
                _visit = new PracticeVisit(lease, run, input, system);
                run = null;
                lease = null;
                _offered = null;
                _notice = null;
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
