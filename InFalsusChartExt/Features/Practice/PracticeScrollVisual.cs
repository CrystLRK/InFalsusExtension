using System;
using UnityEngine;
#if MELONLOADER
using Il2Cppifapp.Game.Common;
using Il2Cppifapp.Game.Scenes.Game;
#else
using ifapp.Game.Common;
using ifapp.Game.Scenes.Game;
#endif

namespace InFalsusChartExt
{
    // One adjusted practice attempt. The note clock is already scaled; the
    // lane UV clock is in wall seconds, so it needs the original depth.
    internal sealed class PracticeScrollVisual : IDisposable
    {
        private readonly int _generation = ChartExtState.CompileGeneration;
        private readonly IntPtr _track;
        internal readonly double Depth;
        internal readonly float Rate;
        private readonly Lane _left = new(), _right = new();
        private int _lastFrame = -1;
        private double _phase;
        private bool _started, _running, _fault;

        internal PracticeScrollVisual(Track track, double depth, decimal rate)
        {
            _track = track.Pointer;
            Depth = depth;
            Rate = (float)rate;
        }

        internal bool Matches(Track track) => track != null && track.Pointer == _track &&
            _generation == ChartExtState.CompileGeneration;

        internal void RestoreLanes()
        {
            try { _left.Restore(); }
            catch (Exception e) { Fail(e); }
            try { _right.Restore(); }
            catch (Exception e) { Fail(e); }
        }

        internal void Present(Track track, bool playing)
        {
            if (_fault || !Matches(track)) return;
            try
            {
                int frame = Time.frameCount;
                var left = track.IfceRef0326;
                var right = track.IfceRef0327;
                if (left == null || right == null) return;
                if (!_started)
                {
                    if (!playing) return;
                    _phase = left.GetTextureOffset(Lane.EnabledMap).y;
                    _started = true;
                }
                else if (playing && _running && frame != _lastFrame)
                {
                    double delta = BeforeUpdateHook.IfceRef0328;
                    if (double.IsFinite(delta) && delta > 0)
                        _phase = (_phase + delta * Depth * .5d) % 1d;
                }
                _running = playing;
                _lastFrame = frame;
                _left.Apply(track.leftLane, left, (float)_phase);
                _right.Apply(track.rightLaneElements.Lane, right, (float)_phase);
            }
            catch (Exception e) { Fail(e); RestoreLanes(); }
        }

        private void Fail(Exception e)
        {
            if (!_fault) ChartExtMod.Log.Warning("[Practice lane texture] " + e.Message);
            _fault = true;
        }

        public void Dispose() => RestoreLanes();

        private sealed class Lane
        {
            internal static readonly int EnabledMap = Shader.PropertyToID("_EnabledTexture");
            private static readonly int DisabledMap = Shader.PropertyToID("_DisabledTexture");
            private static readonly int EnabledST = Shader.PropertyToID("_EnabledTexture_ST");
            private static readonly int DisabledST = Shader.PropertyToID("_DisabledTexture_ST");
            private readonly MaterialPropertyBlock _before = new(), _draw = new();
            private MeshRenderer _renderer;
            private Vector4 _enabled, _disabled;

            internal void Apply(MeshRenderer renderer, Material source, float y)
            {
                if (renderer == null || !source.HasProperty(EnabledMap) || !source.HasProperty(DisabledMap)) return;
                renderer.GetPropertyBlock(_before);
                renderer.GetPropertyBlock(_draw);
                _enabled = Coordinates(source, EnabledMap, EnabledST, y);
                _disabled = Coordinates(source, DisabledMap, DisabledST, y);
                _draw.SetVector(EnabledST, _enabled);
                _draw.SetVector(DisabledST, _disabled);
                _renderer = renderer;
                renderer.SetPropertyBlock(_draw);
            }

            private Vector4 Coordinates(Material material, int map, int st, float y)
            {
                if (_before.HasVector(st))
                {
                    var prior = _before.GetVector(st);
                    return new Vector4(prior.x, prior.y, prior.z, y);
                }
                Vector2 scale = material.GetTextureScale(map);
                return new Vector4(scale.x, scale.y, material.GetTextureOffset(map).x, y);
            }

            internal void Restore()
            {
                var renderer = _renderer;
                _renderer = null;
                if (renderer == null) return;
                renderer.GetPropertyBlock(_draw);
                if (_draw.GetVector(EnabledST).Equals(_enabled) && _draw.GetVector(DisabledST).Equals(_disabled))
                    renderer.SetPropertyBlock(_before);
            }
        }
    }
}
