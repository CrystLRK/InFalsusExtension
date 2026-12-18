using System;
using System.Collections.Generic;
using InFalsusChartExt.CustomSong.Chart;
using InFalsusChartExt.CustomSong.Audio;
using InFalsusChartExt.CustomSong.Assets;
using InFalsusChartExt.CustomSong.Config;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Install;
using InFalsusChartExt.CustomSong.Scores;

namespace InFalsusChartExt.CustomSong.Lifecycle
{
    internal sealed class InstalledCustomLibrary
    {
        private readonly Dictionary<string, CustomSongPlan> _byBaseName =
            new Dictionary<string, CustomSongPlan>(
                StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CustomChartPlan> _byLogicalKey =
            new Dictionary<string, CustomChartPlan>(
                StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CustomChartPlan> _byParserKey =
            new Dictionary<string, CustomChartPlan>(
                StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<ushort, CustomSongPlan>
            _byRuntimeId =
                new Dictionary<ushort, CustomSongPlan>();

        internal CustomLibraryPlan Plan { get; }
        internal CustomSongPlan ActiveSong { get; private set; }
        internal CustomChartPlan ActiveChart { get; private set; }
        internal bool SelectionCurrent { get; private set; }

        internal InstalledCustomLibrary(CustomLibraryPlan plan)
        {
            Plan = plan;
            foreach (CustomPackPlan pack in plan.Packs)
            {
                foreach (CustomSongPlan song in pack.Songs)
                {
                    _byBaseName.Add(song.BaseName, song);
                    if (song.RuntimeSongId != 0)
                        _byRuntimeId[song.RuntimeSongId] = song;
                    foreach (CustomChartPlan chart in song.Charts)
                    {
                        _byLogicalKey.Add(
                            chart.LogicalChartKey, chart);
                        if (!_byParserKey.ContainsKey(chart.ParserKey))
                            _byParserKey.Add(chart.ParserKey, chart);
                    }
                }
            }
        }

        internal bool TryGetSongByBaseName(
            string baseName,
            out CustomSongPlan song) =>
            _byBaseName.TryGetValue(baseName ?? "", out song);

        internal bool TryGetSongByRuntimeId(
            ushort songId,
            out CustomSongPlan song) =>
            _byRuntimeId.TryGetValue(songId, out song);

        internal bool TryGetSongForAudioName(
            string audioName,
            out CustomSongPlan song)
        {
            song = null;
            if (string.IsNullOrWhiteSpace(audioName))
                return false;
            string stem = System.IO.Path.GetFileNameWithoutExtension(
                audioName);
            if (_byBaseName.TryGetValue(stem, out song))
                return true;
            // Audio names are the installed song BaseName (with any
            // extension stripped). Do not fall back to substring matching:
            // an official preview such as "a la mode" must never resolve to
            // an unrelated custom song whose name happens to contain it.
            foreach (CustomSongPlan candidate in _byBaseName.Values)
            {
                if (string.Equals(
                        stem,
                        candidate.Config.Id,
                        StringComparison.OrdinalIgnoreCase))
                {
                    song = candidate;
                    return true;
                }
            }
            return false;
        }

        internal bool TryGetChartByLogicalKey(
            string key,
            out CustomChartPlan chart) =>
            _byLogicalKey.TryGetValue(
                ChartLogicalKey(key), out chart);

        internal bool TryGetChartByParserKey(
            string key,
            out CustomChartPlan chart) =>
            _byParserKey.TryGetValue(key ?? "", out chart);

        private static string ChartLogicalKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return string.Empty;
            return System.IO.Path.GetFileNameWithoutExtension(
                key.Trim());
        }

        internal void Select(CustomChartPlan chart)
        {
            ActiveChart = chart;
            ActiveSong = chart?.Song;
            SelectionCurrent = chart is not null;
            SongLibraryInstaller.UpdatePreviewForChart(chart);
        }

        internal void ClearSelection()
        {
            SelectionCurrent = false;
        }
    }

    internal static class CustomSongRuntime
    {
        private static readonly object Gate = new object();
        private static InstalledCustomLibrary _installed;
        private static CustomLibraryPlan _plan;
        private static bool _scanCompleted;
        private static string _scanReport;
        private static CustomLibraryStartupJob _startup;
        private static CustomLibraryGeneration _initialGeneration;
        internal static readonly CustomLibraryGenerationStore Generations = new();
        private static ValidatedCustomLibrary _preparedLibrary;
        private static ValidatedCustomLibrary _validated;
        private static bool _startupFailed;
        internal static long ValidatedGeneration => _validated?.Generation ?? 0;
        internal static bool StartupFailed => _startupFailed;
        internal static bool TryGetValidatedChart(CustomChartPlan chart, out ValidatedCustomChartBlueprint blueprint)
        {
            blueprint=null;
            return chart!=null && _installed!=null && _validated!=null &&
                ReferenceEquals(_installed.Plan,_validated.Plan) &&
                _installed.TryGetChartByLogicalKey(chart.LogicalChartKey,out var current) &&
                ReferenceEquals(current,chart) && _validated.TryGet(chart.LogicalChartKey,out blueprint);
        }

        internal static bool IsInstalled =>
            _installed is not null;

        internal static InstalledCustomLibrary Installed =>
            _installed;

        internal static CustomSongPlan ActiveSong =>
            _installed?.ActiveSong;

        internal static CustomChartPlan ActiveChart =>
            _installed?.ActiveChart;

        internal static bool SelectionCurrent =>
            _installed?.SelectionCurrent == true;

        internal static void ClearSelection()
            => _installed?.ClearSelection();

        internal static CustomLibraryPlan ScanIfNeeded()
        {
            lock (Gate)
            {
                if (_scanCompleted || _startupFailed)
                    return _plan;
                if (!StartupLoadingScreen.MigrationCompleted) return null;
                if (_startup==null)
                {
                    if(!CustomSongLaunchRoutes.IsReady)
                        throw new InvalidOperationException("Validated custom launch routes are unavailable; refusing library publication");
                    StartupLoadingScreen.SetStatus("CHECKING CUSTOM CHARTS...");
                    var policy=new CustomCompilePolicy(SkyBlockPolicy.OverlapHitPadding,
                        SkyBlockPolicy.MergeAcrossAuthoredGroups,SkyBlockPolicy.EnableSharedBranchJudgement);
                    _startup=new CustomLibraryStartupJob(CustomSongPaths.ChartsRoot,policy);
                    return null;
                }
                if(!_startup.IsCompleted) return null;
                try
                {
                    _preparedLibrary=_startup.GetCompleted();
                    _initialGeneration=_startup.ClaimGeneration();
                    _plan=_preparedLibrary.Plan;
                    _scanCompleted=true;
                    _scanReport=string.Join(Environment.NewLine,_preparedLibrary.Diagnostics);
                    StartupLoadingScreen.SetValidationSummary(_preparedLibrary.Checked,_preparedLibrary.Rejected);
                    StartupLoadingScreen.SetStatus("PREPARING SONG DATA...");
                    ChartExtMod.Log.Msg($"[CustomSong] startup validation generation={_preparedLibrary.Generation}, checked={_preparedLibrary.Checked}, rejected={_preparedLibrary.Rejected}, cache={_preparedLibrary.AccountedBytes}\n"+_scanReport);
                    return _plan;
                }
                finally { _startup.Dispose(); _startup=null; }
            }
        }

        internal static void MarkInstalled(CustomLibraryPlan plan)
        {
            lock (Gate)
            {
                if(_preparedLibrary==null || !ReferenceEquals(plan,_preparedLibrary.Plan) || !CustomSongLaunchRoutes.IsReady)
                    throw new InvalidOperationException("Custom library publication is not the validated generation");
                var installed=new InstalledCustomLibrary(plan);
                _plan = plan;
                _validated=_preparedLibrary;
                _installed = installed;
                Generations.Initialize(_initialGeneration);
                _initialGeneration = null;
                _startup?.Dispose(); _startup = null;
                StartupLoadingScreen.ShowLibraryReadyStatus();
            }
        }

        internal sealed class ReloadBinding
        {
            private readonly InstalledCustomLibrary _oldInstalled, _nextInstalled;
            private readonly ValidatedCustomLibrary _oldValidated, _oldPrepared, _next;
            private readonly CustomLibraryPlan _oldPlan;
            private readonly string _oldReport;
            private readonly bool _hadSelection;
            private readonly ushort _selectedSong;
            private readonly Il2Cppifapp.Game.Data.ChartDifficultyFlag _selectedDifficulty;
            private bool _published;

            internal ReloadBinding(CustomLibraryGeneration expected, CustomLibraryGeneration next)
            {
                if (expected == null || next == null || !ReferenceEquals(Generations.Active, expected) ||
                    !ReferenceEquals(_validated, expected.Library) || !CustomSongLaunchRoutes.IsReady)
                    throw new InvalidOperationException("Custom library binding generation changed");
                _oldInstalled = _installed; _oldValidated = _validated; _oldPrepared = _preparedLibrary;
                _oldPlan = _plan; _oldReport = _scanReport; _next = next.Library;
                _nextInstalled = new InstalledCustomLibrary(_next.Plan);
                _hadSelection = SongSelectionState.TryGetDifficulty(out _selectedDifficulty);
                _selectedSong = SongSelectionState.SongId;
            }

            internal void Publish()
            {
                lock (Gate)
                {
                    if (_published || !ReferenceEquals(_installed, _oldInstalled) || !ReferenceEquals(_validated, _oldValidated))
                        throw new InvalidOperationException("Installed custom library changed during reload");
                    _published = true;
                    _installed = _nextInstalled; _validated = _next; _preparedLibrary = _next;
                    _plan = _next.Plan; _scanReport = string.Join(Environment.NewLine, _next.Diagnostics);
                    SongSelectionState.Reset();
                }
            }

            internal void Restore()
            {
                if (!_published) return;
                lock (Gate)
                {
                    _installed = _oldInstalled; _validated = _oldValidated; _preparedLibrary = _oldPrepared;
                    _plan = _oldPlan; _scanReport = _oldReport;
                    if (_hadSelection) SongSelectionState.Set(_selectedSong, _selectedDifficulty);
                    else SongSelectionState.Reset();
                    _published = false;
                }
            }
        }

        internal static bool TryGetSongByLogicalKey(
            string key,
            out CustomSongPlan song)
        {
            song = null;
            if (_installed is null ||
                !_installed.TryGetChartByLogicalKey(key, out var chart))
            {
                return false;
            }
            song = chart.Song;
            return true;
        }

        internal static bool TryGetChartByLogicalKey(
            string key,
            out CustomChartPlan chart)
        {
            chart = null;
            return _installed is not null &&
                   _installed.TryGetChartByLogicalKey(key, out chart);
        }

        internal static bool TryGetChartByParserKey(
            string key,
            out CustomChartPlan chart)
        {
            chart = null;
            return _installed is not null &&
                   _installed.TryGetChartByParserKey(key, out chart);
        }

        internal static bool TryGetChartByAnyKey(
            string key,
            out CustomChartPlan chart) =>
            TryGetChartByLogicalKey(key, out chart) ||
            TryGetChartByParserKey(key, out chart);

        internal static bool TryGetSongByBaseName(
            string baseName,
            out CustomSongPlan song)
        {
            song = null;
            return _installed is not null &&
                   _installed.TryGetSongByBaseName(baseName, out song);
        }

        internal static bool TryGetSongByRuntimeId(
            ushort songId,
            out CustomSongPlan song)
        {
            song = null;
            return _installed is not null &&
                   _installed.TryGetSongByRuntimeId(
                       songId, out song);
        }

        internal static bool TryGetSongForAudioName(
            string audioName,
            out CustomSongPlan song)
        {
            song = null;
            return _installed is not null &&
                   _installed.TryGetSongForAudioName(
                       audioName, out song);
        }

        internal static void Select(CustomChartPlan chart)
        {
            _installed?.Select(chart);
        }

        internal static string GetTemplateParserKey(
            CustomChartPlan chart) =>
            chart?.TemplateParserKey;

        internal static CustomChartPayload GetPayload(
            CustomChartPlan chart)
        {
            throw new InvalidOperationException("Legacy custom Span payload access has been retired; use the validated launch request.");
        }

        internal static void Tick()
        {
            _startup?.Tick();
            CustomSongLaunchRoutes.Tick();
            SongLibraryInstaller.Tick();
            CustomLibraryReloadCoordinator.Tick();
#if LAYER_CANVAS
            JacketAddressablesNativeHook.CollectReleased();
#endif
            DifficultyPageAppearance.TickLocalization();
            DifficultyFrameMaterials.Flush();
            if (_installed is not null && _installed.Plan.Packs.Count>0)
            {
                CustomScoreRuntime.Tick();
                CustomSongAudioController.Tick();
                JacketMaterialService.Tick();
            }
        }

        internal static void OnDynamicStringsDeserialized(
            Il2Cppifapp.Game.Data.DynamicStringMapping mapping)
        {
            SongLibraryInstaller.ReapplyDisplayMetadata(mapping);
        }

        internal static void OnPackSceneAwake(
            Il2Cppifapp.Game.Data.PackSelectSceneAssets assets)
        {
            SongLibraryInstaller.ApplyPackAssets(assets);
        }

        internal static void Dispose()
        {
            lock (Gate)
            {
                CustomLibraryReloadCoordinator.Dispose();
                _startup?.Dispose(); _startup=null;
                _validated=null; _preparedLibrary=null; _startupFailed=false;
                _installed = null;
                _plan = null;
                CustomSongAudioController.Reset();
                CustomScoreRuntime.Reset();
                SongLibraryInstaller.ResetInstalledSongInfo();
                JacketMaterialService.Dispose();
                PackAssetInstaller.Dispose();
                _initialGeneration?.Dispose(); _initialGeneration = null;
                Generations.Dispose();
                _scanCompleted = false;
                _scanReport = null;
                SongSelectionState.Reset();
            }
        }
        internal static void MarkStartupFailed(Exception error)
        {
            lock(Gate)
            {
                if(_startupFailed) return;
                _startupFailed=true;
                _startup?.Dispose(); _startup=null;
                _plan=null; _preparedLibrary=null;
                _initialGeneration?.Dispose(); _initialGeneration=null;
                Generations.Dispose();
                _installed=null; _validated=null;
                SongLibraryInstaller.ResetInstalledSongInfo();
                JacketMaterialService.Dispose(); PackAssetInstaller.Dispose();
                CustomScoreRuntime.Reset(); CustomSongAudioController.Reset();
                StartupLoadingScreen.SetLibraryFailureSummary();
                ChartExtMod.Log.Error("[CustomSong] startup checking/publication unavailable; original library retained: "+error);
            }
        }
    }
}
