// Code organization: chart runtime context. Runtime behavior is unchanged.
using System;
using System.Collections.Generic;

namespace InFalsusChartExt
{
    internal sealed class ChartRuntimeFrame
    {
        internal string ChartKey;
        internal string Source;
        internal int Generation;
        internal bool IsExtension;
        internal NativeChart NativeChart;
        internal VisualChart VisualChart;
        internal bool CrossingsRestored;
        internal OutsideGround Outside;
        // Bound after _Ib. Never carry this timing across attempts or recompiles.
        internal (IntPtr Player, int Compile, double EndMs) JudgmentTail;
        internal bool SkyMirrored, BombsMirrored, SelectiveVisualsMirrored;
        internal ChartRuntimeRules Rules;
        internal SkyBlockPlan SkyBlocks;
        internal TimingNoInputSkyVisualRuntime.Geometry SkyGeometry;
        internal TimingNoInputSkyVisualRuntime.DecorationHeads PracticeSkyHeads;
        // Per-attempt views. Never serialize these or share them with a sliced plan.
        internal SkyBlock[] BombBlocks = Array.Empty<SkyBlock>();
        internal SkyBlockMember[] BombMembers = Array.Empty<SkyBlockMember>();

        // These display decisions are attempt-local, including for deserialized charts.
        // Mesh adjacency and judgement blocks keep their original ownership.
        private HashSet<long> _bracketHeads;

        internal bool HasBracket(SkyBlockMember member) =>
            _bracketHeads != null && _bracketHeads.Contains(member.Id);

        internal void IndexBrackets()
        {
            if (SkyBlocks == null || SkyBlocks.Members.Count == 0) return;
            var previous = new Dictionary<(SkyBlockMode, int, long), SkyBlockMember>();
            var heads = new HashSet<long>();
            foreach (var current in SkyBlocks.Members)
            {
                var key = (current.Mode, current.TimingGroup, current.AuthoredGroup);
                bool continuation = previous.TryGetValue(key, out var prior) &&
                    prior.StartMs < current.StartMs &&
                    Math.Abs((long)current.StartMs - prior.EndMs) <= 2;
                if (current.IsFirst && !continuation) heads.Add(current.Id);
                previous[key] = current;
            }
            _bracketHeads = heads;
        }

        internal void IndexBombAreas()
        {
            if (SkyBlocks == null) return;
            BombBlocks = SkyBlocks.Blocks.FindAll(b => b.Mode == SkyBlockMode.BombArea).ToArray();
            // Members are ordered by start time. JudgeMembers are ordered by ID.
            var ids = SkyBlocks.JudgeMemberIds;
            BombMembers = SkyBlocks.Members.FindAll(m => m.Mode == SkyBlockMode.BombArea && ids.Contains(m.Id)).ToArray();
        }

        internal BombPlan Bombs;
        internal SkynotePlan Skynotes;

        internal void Dispose()
        {
            NativeChart?.Clear();
            VisualChart?.Clear();
            Rules?.Clear();
            BombBlocks = Array.Empty<SkyBlock>();
            BombMembers = Array.Empty<SkyBlockMember>();
            SkyBlocks?.Clear();
            Outside = null;
            JudgmentTail = default;
            NativeChart = null;
            VisualChart = null;
            Rules = null;
            SkyBlocks = null;
            SkyGeometry = null;
            PracticeSkyHeads = null;
            _bracketHeads = null;
            SkyMirrored = BombsMirrored = SelectiveVisualsMirrored = false;
            Bombs = null;
            Skynotes = null;
        }
    }

    /// <summary>
    /// Owns the current chart's extension-side data and visual-note catalog.
    /// </summary>
    internal static class ChartRuntimeContext
    {
        private static ChartRuntimeFrame _current;
        private static int _beginLogs;
        private static int _errors;

        internal static ChartRuntimeFrame Current => _current;

        internal static bool IsActive =>
            _current != null &&
            _current.Generation == ChartExtState.ChartGeneration;

        internal static void Begin(ChartIngressResult ingress)
        {
            ChartRuntimeFrame prepared = Prepare(ingress);
            InstallPrepared(prepared);
        }

        internal static ChartRuntimeFrame Prepare(
            ChartIngressResult ingress)
        {
            if (ingress == null)
                return null;
            var prepared = new ChartRuntimeFrame
            {
                ChartKey = ingress.ChartKey,
                Source = ingress.Source,
                Generation = ingress.Generation,
                IsExtension = ingress.IsExtension,
                NativeChart = ingress.NativeChart,
                VisualChart = ingress.VisualChart,
                Rules = ingress.Rules,
                SkyBlocks = ingress.SkyBlocks,
                Bombs = ingress.Bombs,
                Skynotes = ingress.Skynotes,
            };
            prepared.IndexBombAreas();
            prepared.IndexBrackets();
            ingress.NativeChart = null;
            ingress.VisualChart = null;
            ingress.Rules = null;
            ingress.SkyBlocks = null;
            ingress.Bombs = null;
            ingress.Skynotes = null;
            return prepared;
        }

        internal static void InstallPrepared(
            ChartRuntimeFrame prepared)
        {
            if (prepared == null)
            {
                DisposeCurrent();
                return;
            }
            DisposeCurrent();
            _current = prepared;
            ReplayDiagnostics.Begin(prepared);

            if (_beginLogs < 24)
            {
                _beginLogs++;
                LogCurrent();
            }
        }

        internal static void DiscardPrepared(
            ChartRuntimeFrame prepared)
        {
            if (prepared == null)
                return;
            try { prepared.Dispose(); }
            catch { }
        }

        private static void LogCurrent()
        {
            try
            {
                ChartExtMod.Log.Msg(
                    $"[ChartExt] ingress: key='{_current.ChartKey}', " +
                    $"generation={_current.Generation}, " +
                    $"native={_current.NativeChart.Count}, " +
                    $"visual={_current.VisualChart.Count}, " +
                    $"rules={_current.Rules.NoteTimingGroups.Count}/" +
                    $"{_current.Rules.ShowTextCount}/" +
                    $"{_current.Rules.SceneControlCount}/" +
                    $"{_current.Rules.SkyColorCount}, " +
                    $"blocks={_current.SkyBlocks?.Blocks.Count ?? 0}, " +
                    $"shared-layers={_current.SkyBlocks?.SharedLayers.Count ?? 0}, " +
                    $"bombs={_current.Bombs?.Count ?? 0}");
            }
            catch { }
        }

        internal static void ResetForChartSwitch()
        {
            DisposeCurrent();
            _beginLogs = 0;
        }

        private static void DisposeCurrent()
        {
            ChartRuntimeFrame current = _current;
            _current = null;
            if (current == null) return;
            ReplayDiagnostics.Finish("dispose");
            try
            {
                current.Dispose();
            }
            catch (Exception e)
            {
                if (_errors++ < 10)
                    ChartExtMod.Log.Error(
                        "[ChartExt] chart context dispose failed: " + e.Message);
            }
        }
    }
}
