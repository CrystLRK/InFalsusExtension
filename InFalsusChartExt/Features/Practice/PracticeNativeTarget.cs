using System;
using System.IO;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using IfceRef0008;
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using IfceRef0009;
using ifapp.Game;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>A source identity kept across attempts in the same practice visit.</summary>
    internal sealed class PracticeNativeTarget : IDisposable
    {
        private readonly ReplayOfficialChart _official;
        private readonly PracticeOfficialChartSource _officialSource;
        private readonly CustomLibraryGeneration _generation;
        private readonly CustomChartPlan _chart;
        private readonly ValidatedCustomChartBlueprint _blueprint;
        private readonly IDisposable _libraryLease;
        private readonly SongInfo _song;
        private readonly ChartDifficultyFlag _difficulty;
        private bool _disposed;

        internal string Key { get; }
        internal PlaybackRanges.ChartKey RangeKey { get; }
        internal PracticeAudioAsset Audio { get; }
        internal bool IsCustom => _chart != null;

        private PracticeNativeTarget(SongInfo song, ReplayOfficialChart official, PracticeOfficialChartSource source)
        {
            _song = song;
            _difficulty = official.Difficulty;
            _official = official;
            _officialSource = source;
            Key = official.Key;
            RangeKey = PlaybackRanges.ChartKey.From(official.Target);
            Audio = source.Audio;
        }

        private PracticeNativeTarget(SongInfo song, CustomLibraryGeneration generation, CustomChartPlan chart,
            ValidatedCustomChartBlueprint blueprint, ReplayFileIdentity version, string audioPath)
        {
            _song = song;
            _difficulty = chart.Difficulty;
            _generation = generation;
            _chart = chart;
            _blueprint = blueprint;
            Key = song.BaseName + chart.Slot + ".spc";
            RangeKey = PlaybackRanges.ChartKey.From(new ReplayTarget(ReplaySongSource.Custom,
                chart.Song.Config.Id, (byte)chart.Slot, version));
            Audio = PracticeAudioAsset.LocalFile(audioPath);
            if (generation.CanRestore)
                _libraryLease = generation.Acquire();
        }

        internal static PracticeNativeTarget Capture(SongSelectScene source, IfceRef0064 payload)
        {
            if (source == null || !IsFreePlay(payload) || !source.IfceRef0069())
                return null;
            SongInfo song = payload.IfceRef0070;
            if (source.IfceRef0056.Value != song.Id.Value || source.IfceRef0057 != payload.IfceRef0071)
                return null;
            return Capture(source.dataAccess, payload);
        }

        internal static PracticeNativeTarget Capture(GameScene source, IfceRef0064 payload) =>
            PracticeRuntime.ReadyPause(source) ? Capture(source.dataAccess, payload) : null;

        private static PracticeNativeTarget Capture(DataAccess access, IfceRef0064 payload)
        {
            SongInfo song = payload.IfceRef0070;
            byte slot = (byte)payload.IfceRef0071 switch { 1 => 0, 2 => 1, 4 => 2, 8 => 3, _ => 255 };
            if (slot >= 4)
                return null;

            if (!CustomSongRuntime.TryGetSongByRuntimeId(song.Id.Value, out var custom))
            {
                var expected = new ReplayTarget(ReplaySongSource.Official, song.BaseName, slot, default);
                if (!ReplayOfficialChart.TryForPlayback(expected, out var official) ||
                    !official.TryGetPlayableSong(access, out _) ||
                    !PracticeOfficialChartSource.TryRead(song.BaseName, slot, out var prepared))
                    return null;
                return new PracticeNativeTarget(song, official, prepared);
            }

            if (!string.Equals(custom.BaseName, song.BaseName, StringComparison.Ordinal))
                return null;
            var generation = CustomSongRuntime.Generations.Active;
            var profile = BuildProfile.Current;
            if (generation == null || generation.Retired || profile == null)
                return null;
            foreach (var chart in custom.Charts)
            {
                if (chart.Slot != slot)
                    continue;
                string audioPath = chart.Song.AudioFor(chart.Slot);
                if (!File.Exists(audioPath) ||
                    !CustomSongRuntime.TryGetValidatedChart(chart, out var blueprint) ||
                    blueprint.LibraryGeneration != generation.Number ||
                    !ReplayVersions.TryForCustom(generation, chart, profile.GameAssemblyHash, profile.MetadataHash,
                        ReplayVersions.VersionTwoRulesSha256, out var version))
                    return null;
                return new PracticeNativeTarget(song, generation, chart, blueprint, version, audioPath);
            }
            return null;
        }

        internal bool Matches(IfceRef0064 payload) => !_disposed && IsFreePlay(payload) &&
            payload.IfceRef0070.Id.Value == _song.Id.Value && payload.IfceRef0071 == _difficulty &&
            string.Equals(payload.IfceRef0070.BaseName, _song.BaseName, StringComparison.Ordinal);

        internal IDisposable RetainAudioSource()
        {
            RequireSource();
            return _generation?.CanRestore == true ? _generation.Acquire() : null;
        }

        internal void ArmPracticeRecording(GameScene scene) =>
            ReplayPlayerCapture.ObserveInstalledPracticeTarget(scene, _generation, _chart, practice: true);

        internal void ArmNormalRecording(GameScene scene)
        {
            if (IsCustom)
            {
                CustomRatingRun.Begin(scene, _chart);
                ReplayPlayerCapture.ObserveInstalledPracticeTarget(scene, _generation, _chart, practice: false);
            }
        }

        internal CustomSnapshotRoot PrepareModel(PlaybackRange? slice,
            out TimingNoInputSkyVisualRuntime.DecorationHeads skyHeads)
        {
            RequireSource();
            var root = _blueprint != null ? _blueprint.Instantiate() : _officialSource.Instantiate();
            skyHeads = null;
            if (slice is { } range)
            {
                if (_blueprint != null)
                    skyHeads = TimingNoInputSkyVisualRuntime.DecorationHeads.BeforeSlice(root, range);
                PracticeNativeChart.RetainRange(root, range);
            }
            return root;
        }

        internal void Install(GameScene scene, CustomSnapshotRoot root, OwnedNativeChartModel model,
            TimingNoInputSkyVisualRuntime.DecorationHeads skyHeads)
        {
            RequireSource();
            if (scene == null || GameScene.IfceRef0034?.Pointer != scene.Pointer || !Matches(GameScene.IfceRef0088))
                throw new InvalidOperationException("The practice scene target changed before installation.");

            if (_blueprint == null)
            {
                scene.IfceRef0128(_official.Key, model?.Model ?? IfceRef0065.IfceRef0318(_official.Key));
                return;
            }

            if (root == null || model?.Model == null)
                throw new InvalidOperationException("Missing prepared custom practice chart.");
            using var prepared = new PreparedCustomChartState(root, anomalyEnabled: false, practiceSkyHeads: skyHeads);
            CustomSongRuntime.Select(_chart);
            prepared.Install(_blueprint);
            SkynoteRuntime.InstallOwnedSource(model.Model, Key);
            using (SongTitleFontFallback.PrepareGameplayTitle(scene, _song.Id))
                model.Load(Key, () => scene.IfceRef0128(Key, model.Model));
            SkynoteRuntime.RequireReady();
            FreeGround.RequireReady();
            DifficultyPageAppearance.ApplyGameplay(scene, _chart);
        }

        private void RequireSource()
        {
            if (_disposed || (_generation != null &&
                (_generation.Retired || !ReferenceEquals(CustomSongRuntime.Generations.Active, _generation) ||
                    !CustomSongRuntime.TryGetValidatedChart(_chart, out var blueprint) ||
                    !ReferenceEquals(_blueprint, blueprint))))
                throw new InvalidOperationException("The practice chart is no longer installed.");
        }

        internal static bool IsFreePlay(IfceRef0064 payload) => payload != null &&
            (byte)payload.IfceRef0117 == 3 && (byte)payload.IfceRef0118 == 0 &&
            payload.IfceRef0073.underlyingValue == 0 && payload.IfceRef0116.Value == 0;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _officialSource?.Dispose();
            _libraryLease?.Dispose();
        }
    }
}
