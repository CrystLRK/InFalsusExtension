using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if BEPINEX
using GameScene = ifapp.Game.Scenes.GameScene;
#else
using GameScene = Il2Cppifapp.Game.Scenes.GameScene;
#endif

namespace InFalsusChartExt
{
    internal static class HudDisplay
    {
        // Mode 7 uses the numeric argument for the HUD target, never a timing group.
        internal static ChartExtState.SceneControlEntry Read(Icp1Codec.Note note, int order)
        {
            var a = note.Pairs;
            if (note.StartMs > int.MaxValue || note.EndMs != 0 || note.Group != 0 ||
                (uint)a[0] > 255 || a[1] != 255 || (uint)a[2] > 4 || a[3] != 1 ||
                a[4] < 0 || a[5] != 1 || a[6] != 0 || a[7] != 1)
                throw new InvalidDataException("Invalid huddisplay at " + order);
            return new ChartExtState.SceneControlEntry { Mode = ChartExtState.SceneHudDisplay,
                TimeMs = (int)note.StartMs, Value = a[0], GroupId = a[2], DurationMs = a[4], SourceOrder = order };
        }

        private readonly record struct Fade(int Time, int Duration, float From, float To)
        {
            internal float At(double time) => Duration == 0 ? To :
                Mathf.Lerp(From, To, (float)((time - Time) / Duration));
        }

        private sealed class Layer
        {
            internal readonly List<Fade> Events = new();
            private readonly List<HudDrawCopy> _copies = new();
            private IntPtr _owner;
            internal float At(double time)
            {
                int lo = 0, hi = Events.Count;
                while (lo < hi)
                {
                    int mid = (lo + hi) >> 1;
                    if (Events[mid].Time <= time) lo = mid + 1;
                    else hi = mid;
                }
                return lo == 0 ? 1 : Events[lo-1].At(time);
            }
            internal void Add(ChartExtState.SceneControlEntry e) =>
                Events.Add(new Fade(e.TimeMs, e.DurationMs, At(e.TimeMs), e.Value / 255f));

            private void Bind(GameObject root)
            {
                if (!root) return;
                foreach (var mesh in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!mesh || mesh.gameObject.name == "SongTitleMask") continue;
                    bool found = false;
                    foreach (var existing in _copies) if (existing.Source == mesh) { found = true; break; }
                    if (!found) _copies.Add(new HudDrawCopy(mesh));
                }
            }
            internal void Show(GameScene scene, int index, float factor)
            {
                if (!scene || factor >= 1f) { Release(); return; }
                if (_owner != scene.Pointer)
                {
                    Release();
                    switch (index)
                    {
                        case 0: Bind(scene.scoreContainer?.gameObject); break;
                        case 1: Bind(scene.songInfoContainer?.gameObject); break;
                        case 2: Bind(scene.clearStateContainer?.gameObject); break;
                        case 3: Bind(scene.comboText?.gameObject); Bind(scene.comboTextBackingObject); break;
                    }
                    if (_copies.Count > 0) _owner = scene.Pointer;
                }
                foreach (var copy in _copies) copy.Draw(factor);
            }
            internal void Release()
            {
                foreach (var copy in _copies) copy.Dispose();
                _copies.Clear();
                _owner = IntPtr.Zero;
            }
        }

        private static readonly Layer[] Layers = { new(), new(), new(), new() };
        private static int _generation = -1;
        private static bool _active;
        internal static void Reset()
        {
            foreach (var layer in Layers) { layer.Release(); layer.Events.Clear(); }
            _active = false;
            _generation = -1;
        }
        private static void Prepare()
        {
            Reset();
            _generation = ChartExtState.ChartGeneration;
            // Keep authored entries (including the chart tail) intact, just as SCREEN does.
            if (CustomPreparedBindingScope.SuppressOwnedScreen) return;
            List<ChartExtState.SceneControlEntry> controls = null;
            foreach (var e in ChartExtState.SceneControls)
                if (e.Mode == ChartExtState.SceneHudDisplay) (controls ??= new()).Add(e);
            if (controls == null) return;
            controls.Sort((a,b) => a.TimeMs != b.TimeMs ? a.TimeMs.CompareTo(b.TimeMs) :
                a.SourceOrder.CompareTo(b.SourceOrder));
            foreach (var e in controls)
                for (int i = 0; i < Layers.Length; ++i)
                    if (e.GroupId == 0 || e.GroupId == i+1) Layers[i].Add(e);
            _active = true;
        }
        internal static void LateTick()
        {
            try
            {
                if (_generation != ChartExtState.ChartGeneration) Prepare();
                if (!_active) return;
                var scene = GameScene.IfceRef0034;
                double time = scene ? TimingGroupRuntime.CurrentMs() : double.NaN;
                for (int i = 0; i < Layers.Length; ++i)
                {
                    var layer = Layers[i];
                    if (layer.Events.Count != 0)
                        layer.Show(scene, i, double.IsFinite(time) ? layer.At(time) : 1);
                }
            }
            catch (Exception ex)
            {
                Reset();
                _generation = ChartExtState.ChartGeneration;
                ChartExtMod.Log.Error("[huddisplay] " + ex);
            }
        }
    }
}
