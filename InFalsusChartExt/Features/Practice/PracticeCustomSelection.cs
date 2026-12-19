using System;
using System.IO;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Data;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>Read-only handoff from an owned custom song selection to a practice run.</summary>
    internal sealed class PracticeCustomSelection
    {
        private readonly SongSelectScene _source;
        private readonly int _instance;
        private readonly SceneKey _sceneHandle;
        private readonly ushort _songId;
        private readonly ChartDifficultyFlag _difficulty;
        private readonly CustomLibraryGeneration _generation;
        private readonly CustomChartPlan _chart;
        private readonly ValidatedCustomChartBlueprint _blueprint;

        private PracticeCustomSelection(SongSelectScene source, ushort songId, ChartDifficultyFlag difficulty,
            CustomLibraryGeneration generation, CustomChartPlan chart, ValidatedCustomChartBlueprint blueprint)
        {
            _source = source;
            _instance = source.GetInstanceID();
            _sceneHandle = source.gameObject.scene.IdentityKey();
            _songId = songId;
            _difficulty = difficulty;
            _generation = generation;
            _chart = chart;
            _blueprint = blueprint;
        }

        internal static bool TryCapture(SongSelectScene source, out PracticeCustomSelection selection)
        {
            selection = null;
            if (!TryReadSelection(source, out var song, out var difficulty))
                return false;
            var generation = CustomSongRuntime.Generations.Active;
            foreach (var chart in song.Charts)
            {
                if (chart.Difficulty != difficulty)
                    continue;
                if (!CustomSongRuntime.TryGetValidatedChart(chart, out var blueprint) ||
                    generation?.Number != blueprint.LibraryGeneration || generation.Retired)
                    return false;
                selection = new PracticeCustomSelection(source, song.RuntimeSongId, difficulty,
                    generation, chart, blueprint);
                return true;
            }
            return false;
        }

        internal static bool CanOffer(SongSelectScene source) =>
            TryReadSelection(source, out _, out _);

        internal SongSelectScene SourceScene => _source;

        internal bool TryGetReplayVersion(string gameAssemblySha256, string metadataSha256,
            string rulesSha256, out ReplayFileIdentity identity)
        {
            identity = default;
            return IsCurrent() && ReplayVersions.TryForCustom(_generation, _chart,
                gameAssemblySha256, metadataSha256, rulesSha256, out identity);
        }

        internal bool TryPrepare(out ChartSource chartSource)
        {
            chartSource = null;
            if (!IsCurrent() || !ChartSource.TryCreate(_generation, _chart, _blueprint, out var prepared))
                return false;

            bool accepted = false;
            try
            {
                if (!IsCurrent())
                    return false;
                chartSource = prepared;
                accepted = true;
                return true;
            }
            finally
            {
                if (!accepted)
                    prepared.Dispose();
            }
        }

        private bool IsCurrent() => TryReadSelection(_source, out var song, out var difficulty) &&
            _source.GetInstanceID() == _instance && _source.gameObject.scene.IdentityKey() == _sceneHandle &&
            song.RuntimeSongId == _songId && difficulty == _difficulty && ReferenceEquals(song, _chart.Song) &&
            ReferenceEquals(CustomSongRuntime.Generations.Active, _generation) && !_generation.Retired &&
            CustomSongRuntime.TryGetValidatedChart(_chart, out var blueprint) && ReferenceEquals(blueprint, _blueprint);

        private static bool TryReadSelection(SongSelectScene source, out CustomSongPlan song,
            out ChartDifficultyFlag difficulty)
        {
            song = null;
            if (!TryReadSelectedSlot(source, out ushort songId, out string baseName, out difficulty) ||
                !CustomSongRuntime.TryGetSongByRuntimeId(songId, out var candidate) ||
                !string.Equals(candidate.BaseName, baseName, StringComparison.Ordinal))
                return false;
            song = candidate;
            return true;
        }

        internal static bool TryReadSelectedSlot(SongSelectScene source, out ushort songId,
            out string baseName, out ChartDifficultyFlag difficulty)
        {
            songId = default;
            baseName = null;
            difficulty = default;
            if (source == null || !source.gameObject.activeInHierarchy || source.DisableInputEvents ||
                !source.gameObject.scene.isLoaded || !OwnedCustomLibraryMenuFlow.InputHeadIs(source))
                return false;

            var rows = source.IfceRef0066;
            int cursor = source.IfceRef0067;
            if (rows == null || cursor < 0 || cursor >= rows.Count)
                return false;
            var row = rows[cursor];
            if (row == null)
                return false;
            var selected = row.IfceRef0068;
            if (selected.Id.Value != source.IfceRef0056.Value)
                return false;

            songId = selected.Id.Value;
            baseName = selected.BaseName;
            difficulty = source.IfceRef0057;
            return true;
        }

        /// <summary>Practice owns this lease until its last chart and audio consumer has stopped.</summary>
        internal sealed class ChartSource : PracticeChartSource
        {
            private ValidatedCustomChartBlueprint _blueprint;
            private IDisposable _audioLease;
            internal string AudioPath { get; }
            internal override PracticeAudioAsset Audio => PracticeAudioAsset.LocalFile(AudioPath);

            private ChartSource(ValidatedCustomChartBlueprint blueprint, string audioPath, IDisposable audioLease)
            {
                _blueprint = blueprint;
                AudioPath = audioPath;
                _audioLease = audioLease;
            }

            internal static bool TryCreate(CustomLibraryGeneration generation, CustomChartPlan chart,
                ValidatedCustomChartBlueprint blueprint, out ChartSource source)
            {
                source = null;
                if (generation == null || generation.Retired || chart?.Song == null || blueprint == null ||
                    generation.Number != blueprint.LibraryGeneration ||
                    !string.Equals(chart.ParserKey, blueprint.ParserKey, StringComparison.Ordinal) ||
                    !string.Equals(chart.LogicalChartKey, blueprint.LogicalKey, StringComparison.Ordinal) ||
                    !generation.Library.TryGet(chart.LogicalChartKey, out var current) || !ReferenceEquals(current, blueprint))
                    return false;

                IDisposable lease = null;
                try
                {
                    if (generation.CanRestore)
                        lease = generation.Acquire();
                    string audioPath = chart.Song.AudioFor(chart.Slot);
                    if (!File.Exists(audioPath))
                        return false;
                    source = new ChartSource(blueprint, audioPath, lease);
                    lease = null;
                    return true;
                }
                finally
                {
                    lease?.Dispose();
                }
            }

            internal override CustomSnapshotRoot Instantiate() =>
                (_blueprint ?? throw new ObjectDisposedException(nameof(ChartSource))).Instantiate();

            public override void Dispose()
            {
                _blueprint = null;
                _audioLease?.Dispose();
                _audioLease = null;
            }
        }
    }
}
