#if LAYER_CANVAS
using System;
using UnityEngine;

namespace InFalsusChartExt
{
    // Main-thread view. Consume a report once, even if the UI cannot be built.
    internal sealed class PlaybackNotice
    {
        private readonly string _name;
        private readonly float _top;
        private string _pending;
        private float _until;
        private Canvas _canvas;
        private bool _warned;

        internal PlaybackNotice(string name, float top) { _name = name; _top = top; }
        internal bool Active => _pending != null || !ReferenceEquals(_canvas, null);

        internal void Report(string text, float seconds)
        {
            _pending = text;
            _until = Time.realtimeSinceStartup + seconds;
        }

        internal void Tick()
        {
            if (!Active) return;
            try
            {
                if (Time.realtimeSinceStartup >= _until) { Clear(); return; }
                if (_pending == null) return;
                string message = _pending;
                Clear();
                _canvas = RuntimeCanvasUi.CreateCanvas(_name, 32000);
                _canvas.GetComponent<CanvasGroup>().blocksRaycasts = false;
                var panel = RuntimeCanvasUi.CreatePanel(_canvas.transform, new Vector2(1100, 104),
                    new Vector2(20, -_top), new Color(0.04f, 0.06f, 0.11f, 0.94f));
                var text = RuntimeCanvasUi.CreateCenteredText(panel, message, 24,
                    new Vector2(1060, 96), 0, TextAnchor.MiddleLeft);
                text.supportRichText = false;
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 14;
                text.resizeTextMaxSize = 24;
            }
            catch (Exception error) { Clear(); Warn(error); }
        }

        internal void Clear()
        {
            _pending = null;
            Canvas old = _canvas;
            _canvas = null;
            if (ReferenceEquals(old, null)) return;
            try { if (old != null) UnityEngine.Object.Destroy(old.gameObject); }
            catch (Exception error) { Warn(error); }
        }

        private void Warn(Exception error)
        {
            if (_warned) return;
            _warned = true;
            ChartExtMod.Log.Warning("[CustomSong] " + _name + " unavailable: " + error.Message);
        }
    }
}
#endif
