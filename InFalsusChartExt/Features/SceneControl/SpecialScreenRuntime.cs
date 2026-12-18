using System;
using System.Collections.Generic;
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Only chart-owned special-screen events; the legacy implementation remains dormant.</summary>
    internal static class SpecialScreenRuntime
    {
        internal static bool ContractEnabled => true;
        private static readonly List<ChartExtState.SceneControlEntry> Events = new List<ChartExtState.SceneControlEntry>();
        private static SpecialScreenTimeline _timeline;
        private static SpecialScreenResources _resources;
        private static SpecialScreenRenderGraph _graph;
        private static Component _owner;
        private static SceneKey _ownerScene;
        private static int _ownerId, _generation = -1, _sourceCount = -1, _cursor;
        private static double _lastNow = double.NaN;
        private static bool _failed, _hasSet;
        private static int _errors;
        internal static bool HasEvents { get { Ensure(); return Events.Count != 0 && !_failed; } }

        private static void Ensure()
        {
            if (_generation == ChartExtState.ChartGeneration && _sourceCount == ChartExtState.SceneControls.Count) return;
            Reset();
            _generation = ChartExtState.ChartGeneration;
            _sourceCount = ChartExtState.SceneControls.Count;
            // Shared chart entries also protect gameplay's authored tail. Only gate our renderer input.
            if (CustomPreparedBindingScope.SuppressOwnedScreen) return;
            foreach (var entry in ChartExtState.SceneControls)
            {
                if (entry.Mode != ChartExtState.SceneScreen) continue;
                if (entry.ScreenEffect != 10 && entry.ScreenEffect < 1000)
                {
                    Fail(new InvalidOperationException("旧screen已暂时弃用，请迁移源谱后重新导入；旧编号不会解释为新效果"));
                    return;
                }
                Events.Add(entry);
                if (entry.ScreenEffect >= 1000 && entry.ScreenOperation == 0) _hasSet = true;
            }
            if (Events.Count != 0)
            {
                Events.Sort(CompareEvents);
                _timeline = new SpecialScreenTimeline();
            }
        }

        private static int CompareEvents(ChartExtState.SceneControlEntry left, ChartExtState.SceneControlEntry right)
        {
            int time = left.TimeMs.CompareTo(right.TimeMs);
            return time != 0 ? time : left.SourceOrder.CompareTo(right.SourceOrder);
        }

        internal static void ObserveOwner(Component owner)
        {
            Ensure();
            if (Events.Count == 0 || _failed || owner == null) return;
            int id = owner.GetInstanceID();
            SceneKey scene = owner.gameObject.scene.IdentityKey();
            if (_owner != null && (_ownerId != id || _ownerScene != scene))
            {
                DropOutputs(); _timeline.Clear(); _cursor = 0; _lastNow = double.NaN;
            }
            _owner = owner; _ownerId = id; _ownerScene = scene;
        }

        internal static void Tick(double nowMs)
        {
            if (!double.IsFinite(nowMs)) return;
            try
            {
                Ensure();
                if (_failed || Events.Count == 0 || _owner == null || !_hasSet) return;
                if (_owner.GetInstanceID() != _ownerId || _owner.gameObject.scene.IdentityKey() != _ownerScene)
                {
                    DropOutputs(); return;
                }
                if (!double.IsNaN(_lastNow) && nowMs + 0.5 < _lastNow)
                {
                    _timeline.Clear(); _cursor = 0;
                }
                if (_resources != null && !_resources.Active) DropOutputs();
#if !LAYER_CANVAS
                while (_cursor < Events.Count && Events[_cursor].TimeMs <= nowMs) _timeline.Apply(Events[_cursor++]);
                _timeline.Evaluate(nowMs); _lastNow = nowMs;
#endif
                if (_resources == null)
                {
                    Camera camera = Camera.main;
                    if (camera == null) return;
                    _resources = new SpecialScreenResources(_timeline, Events, camera, _owner);
#if LAYER_CANVAS
                    _timeline.Clear(); _cursor = 0;
                    if (_resources.NeedsPost)
                    {
                        try { _graph = new SpecialScreenRenderGraph(_resources, _timeline); }
                        catch (Exception error) { ScreenResourceNotice.Report("post / " + error.Message); }
                    }
#else
                    _graph = new SpecialScreenRenderGraph(_resources, _timeline);
#endif
                }
#if LAYER_CANVAS
                int traceCursor = _cursor;
                if (_resources.PrepareFamilies())
                {
                    // Replay without unavailable sources before applying cross-family exclusivity.
                    _timeline.Clear(); _cursor = 0;
                    traceCursor = 0;
                }
                while (_cursor < Events.Count && Events[_cursor].TimeMs <= nowMs)
                {
                    var entry = Events[_cursor++];
                    if (_resources.Accepts(entry.ScreenEffect)) _timeline.Apply(entry);
                }
                _timeline.Evaluate(nowMs); _lastNow = nowMs;
                if (_cursor != traceCursor)
                    foreach (var state in _timeline.States.Values)
                    {
                        var trace = Trace(state.Effect.Name);
                        if (state.Active) trace?.Observe(state);
                        else trace?.Finish(false);
                    }
#endif
                _resources.Tick(nowMs);
#if LAYER_CANVAS
                if (_graph != null && _graph.Failed)
                {
                    var failed = _graph; _graph = null;
                    ScreenResourceNotice.Report("post / render graph unavailable");
                    try { failed.Dispose(); }
                    catch (Exception error) { ChartExtMod.Log.Warning("[ChartExt] SCREEN cleanup: " + error.Message); }
                }
#else
                if (_graph != null && _graph.Failed) Fail(new InvalidOperationException("本谱PP桥已停用，详见渲染错误；已保留原版画面"));
#endif
            }
            catch (Exception error) { Fail(error); }
        }

        internal static void WatchLifetime()
        {
            if (_resources == null) return;
            try { if (!_resources.Active) DropOutputs(); }
            catch (Exception error) { Fail(error); }
        }

        internal static void ApplyExternal(ChartExtState.SceneControlEntry entry)
        {
            // A projected native-story event has no chart-owned resource contract.
            if (_errors++ < 1)
                ChartExtMod.Log.Error("[ChartExt] Legacy external screen projection disabled; special effects require chart statements");
        }

#if LAYER_CANVAS
        // Temporary acceptance trace. Never hold a Unity object across frames.
        private sealed class CrashTrace
        {
            private readonly string _name;
            private int _chart = -1;
            private bool _pending, _done, _sampled;
            private float _requested, _actual;
            private bool _keyword;
            private string _stage;

            internal CrashTrace(string name) => _name = name;

            internal void Observe(SpecialScreenTimeline.State state)
            {
                if (_chart != _generation)
                {
                    _chart = _generation;
                    _pending = _done = _sampled = _keyword = false;
                    _requested = _actual = 0;
                }
                if (_done || _pending || !state.Active ||
                    !CustomPreparedBindingScope.TryGet(ChartExtState.LastChartName, out _)) return;
                _pending = true;
                _stage = "timeline";
                _requested = state.Value[0];
            }

            internal void Sample(Material material, SpecialScreenTimeline.State state)
            {
                if (!_pending || _sampled) return;
                _sampled = true;
                try
                {
                    _actual = material.GetFloat(state.Effect.Parameters[0].Property);
                    _keyword = material.IsKeywordEnabled(state.Effect.Keyword);
                    _stage = "material";
                }
                catch { _stage = "read-failed"; }
            }

            internal void Finish(bool submitted)
            {
                if (!_pending || (submitted && !_sampled)) return;
                _done = true;
                _pending = false;
                try
                {
                    ChartExtMod.Log.Msg($"[ScreenCrash] generation={_chart} effect={_name} stage={_stage} " +
                        $"requested={_requested} material={_actual} keyword={_keyword} submitted={submitted}");
                }
                catch { /* Diagnostics must not affect rendering. */ }
            }
        }

        private static readonly CrashTrace Chrono = new("chronophobia.crash"), Memoire = new("memoire.crash");
        private static CrashTrace Trace(string name) => name switch
        {
            "chronophobia.crash" => Chrono,
            "memoire.crash" => Memoire,
            _ => null
        };

        internal static void TraceMaterial(SpecialScreenTimeline.State state, Material material) =>
            Trace(state.Effect.Name)?.Sample(material, state);

        internal static void TraceSubmitted(string family)
        {
            if (family == "chronophobia") Chrono.Finish(true);
            if (family == "memoire") Memoire.Finish(true);
        }

        private static void TraceEnd()
        {
            Chrono.Finish(false);
            Memoire.Finish(false);
        }
#endif

        private static void Fail(Exception error)
        {
            _failed = true;
            if (_errors++ < 3) ChartExtMod.Log.Error("[ChartExt] Special screen output stopped: " + error);
            DropOutputs();
        }

        private static void DropOutputs()
        {
            try { _graph?.Dispose(); }
            catch (Exception error) { ChartExtMod.Log.Error("[ChartExt] Screen render registration removal failed: " + error.Message); }
            finally
            {
                _graph = null;
                try { _resources?.Dispose(); }
                finally { _resources = null; }
            }
        }

        internal static void Reset()
        {
#if LAYER_CANVAS
            TraceEnd();
#endif
            ScreenResourceNotice.Clear();
            DropOutputs(); Events.Clear(); _timeline = null; _owner = null;
            _generation = -1; _sourceCount = -1; _ownerId = 0; _ownerScene = 0;
            _cursor = 0; _lastNow = double.NaN; _failed = false; _hasSet = false; _errors = 0;
        }
    }
}
