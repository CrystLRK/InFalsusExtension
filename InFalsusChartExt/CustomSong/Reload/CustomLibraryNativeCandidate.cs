using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InFalsusChartExt.CustomSong.Assets;
using InFalsusChartExt.CustomSong.Discovery;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Data;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Data;
#endif
using UnityEngine;

namespace InFalsusChartExt
{
    /// <summary>Complete private copy of the custom installer construction, never publishes live data.</summary>
    internal sealed class CustomLibraryNativeCandidate : IDisposable
    {
        internal readonly CustomLibraryPlan Plan;
        internal readonly System.Collections.Generic.List<SongInfo> CustomSongs = new();
        internal Il2CppReferenceArray<SongInfo> Songs { get; private set; }
        internal Il2CppReferenceArray<PackInfo> Packs { get; private set; }
        internal Il2CppReferenceArray<SongJacketEntry> SongJackets => _privateData.songIdJacketMaterials;
        internal Il2CppReferenceArray<SongDataChartJacketEntry> ChartJackets => _privateData.chartIdJacketMaterials;
        internal JacketAliasOwnership JacketOwnership { get; private set; }
        private SongData _privateData;

        private System.Collections.Generic.IEnumerator<int> _steps;
        private bool _disposed;
        internal bool IsComplete { get; private set; }
        internal long EstimatedBytes { get; }

        internal CustomLibraryNativeCandidate(DataAccess access, CustomLibraryOfficialBaseline baseline,
            CustomLibraryPlan oldPlan, CustomLibraryPlan candidate, long activeBytes, long candidateBytes)
        {
            Plan = candidate ?? throw new ArgumentNullException(nameof(candidate));
            long songs = 0, charts = 0;
            foreach (CustomPackPlan pack in Plan.Packs)
                foreach (CustomSongPlan song in pack.Songs) { songs = checked(songs + 1); charts = checked(charts + song.Charts.Count); }
            EstimatedBytes = checked(8192L * songs + 1024L * charts + 1024L * Plan.Packs.Count +
                256L * (baseline.Songs.Length + baseline.Packs.Length + baseline.SongJackets.Length + baseline.ChartJackets.Length));
            CustomLibraryGenerationStore.CheckMemory(activeBytes, candidateBytes, EstimatedBytes);
            _steps = Build(access, baseline, oldPlan).GetEnumerator();
        }

        internal bool Advance(double maximumMilliseconds = 2)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(CustomLibraryNativeCandidate));
            if (!double.IsFinite(maximumMilliseconds) || maximumMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(maximumMilliseconds));
            if (IsComplete) return true;
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                do
                {
                    if (!_steps.MoveNext()) { _steps.Dispose(); _steps = null; IsComplete = true; return true; }
                }
                while ((System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000.0 /
                    System.Diagnostics.Stopwatch.Frequency < maximumMilliseconds);
                return false;
            }
            catch { Dispose(); throw; }
        }

        private System.Collections.Generic.IEnumerable<int> Build(DataAccess access,
            CustomLibraryOfficialBaseline baseline, CustomLibraryPlan oldPlan)
        {
            baseline.Validate(access.SongData, access.PackData, oldPlan);
            ValidateJacketOwnership(access.SongData, baseline, JacketMaterialService.LibraryOwnership);
            bool completed = false;
            try
            {
                _privateData = ScriptableObject.CreateInstance(Il2CppType.Of<SongData>()).TryCast<SongData>();
                if (_privateData == null) throw new InvalidOperationException("Private custom song data could not be created");
                _privateData.allSongInfo = Prefix(access.SongData.allSongInfo, baseline.Songs.Length);
                _privateData.songIdJacketMaterials = Prefix(access.SongData.songIdJacketMaterials, baseline.SongJackets.Length);
                _privateData.chartIdJacketMaterials = Prefix(access.SongData.chartIdJacketMaterials, baseline.ChartJackets.Length);
                var officialPacks = Prefix(access.PackData.PackInfo, baseline.Packs.Length);
                SongInfo template = FindTemplateSong(_privateData, _privateData.allSongInfo);
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var slugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < _privateData.allSongInfo.Length; i++)
                    if (_privateData.allSongInfo[i] != null) names.Add(_privateData.allSongInfo[i].BaseName);
                for (int i = 0; i < officialPacks.Length; i++)
                    if (officialPacks[i] != null) slugs.Add(officialPacks[i].Slug);
                int songCursor = baseline.Songs.Length, packCursor = baseline.Packs.Length;
                var customPacks = new System.Collections.Generic.List<PackInfo>();
                yield return 0;
                foreach (CustomPackPlan pack in Plan.Packs)
                {
                    if (!slugs.Add(pack.Config.Id) || packCursor > ushort.MaxValue)
                        throw new InvalidOperationException("Candidate custom pack identity/capacity conflict");
                    pack.RuntimePackId = checked((ushort)packCursor++);
                    var ids = new Il2CppStructArray<SongId>(pack.Songs.Count);
                    for (int i = 0; i < pack.Songs.Count; i++)
                    {
                        CustomSongPlan song = pack.Songs[i];
                        if (!names.Add(song.BaseName) || songCursor > ushort.MaxValue)
                            throw new InvalidOperationException("Candidate custom song identity/capacity conflict");
                        song.RuntimeSongId = checked((ushort)songCursor++);
                        song.TemplateSongId = template.Id.Value;
                        ids[i] = new SongId { Value = song.RuntimeSongId };
                        CustomSongs.Add(BuildSong(template, song));
                        yield return 0;
                    }
                    customPacks.Add(BuildPack(pack, ids));
                    yield return 0;
                }
                Songs = new Il2CppReferenceArray<SongInfo>(songCursor);
                for (int i = 0; i < baseline.Songs.Length; i++) { Songs[i] = _privateData.allSongInfo[i]; if ((i & 127) == 127) yield return 0; }
                foreach (SongInfo song in CustomSongs) { Songs[song.Id.Value] = song; yield return 0; }
                Packs = new Il2CppReferenceArray<PackInfo>(packCursor);
                for (int i = 0; i < officialPacks.Length; i++) { Packs[i] = officialPacks[i]; if ((i & 127) == 127) yield return 0; }
                foreach (PackInfo pack in customPacks) { Packs[pack.Id.Value] = pack; yield return 0; }
                JacketOwnership = AppendJackets(_privateData, template, CustomSongs, Plan, access.SongData.Pointer);
                yield return 0;
                AssignChartTemplates(CustomSongs, Plan);
                completed = true;
            }
            finally { if (!completed) ReleaseScratch(); }
        }

        private static Il2CppReferenceArray<T> Prefix<T>(Il2CppReferenceArray<T> source, int count)
            where T : Il2CppSystem.ValueType
        {
            if (source == null || count < 0 || count > source.Length)
                throw new InvalidOperationException("Official native prefix no longer exists");
            var result = new Il2CppReferenceArray<T>(count);
            for (int i = 0; i < count; i++) result[i] = source[i];
            return result;
        }

        private static void ValidateJacketOwnership(SongData data, CustomLibraryOfficialBaseline baseline, JacketAliasOwnership ownership)
        {
            if (data.songIdJacketMaterials.Length != baseline.SongJackets.Length + (ownership?.SongCount ?? 0) ||
                data.chartIdJacketMaterials.Length != baseline.ChartJackets.Length + (ownership?.ChartCount ?? 0))
                throw new InvalidOperationException("Unknown jacket alias owner prevents complete custom reload");
            for (int i = 0; i < baseline.SongJackets.Length; i++)
                if (data.songIdJacketMaterials[i].SongId.Value != baseline.SongJackets[i].SongId.Value)
                    throw new InvalidOperationException("Official song jacket identity changed");
            for (int i = 0; i < baseline.ChartJackets.Length; i++)
                if (!string.Equals(data.chartIdJacketMaterials[i].ChartId, baseline.ChartJackets[i].ChartId, StringComparison.Ordinal))
                    throw new InvalidOperationException("Official chart jacket identity changed");
            if (ownership == null) return;
            foreach (var pair in ownership.SongRows)
                if (!ownership.TrySong(data.Pointer, pair.Key, out int index) || index != pair.Value ||
                    index < baseline.SongJackets.Length || index >= data.songIdJacketMaterials.Length ||
                    data.songIdJacketMaterials[index].SongId.Value != pair.Key)
                    throw new InvalidOperationException("Custom song jacket ownership changed");
            foreach (var pair in ownership.ChartRows)
                if (!ownership.TryChart(data.Pointer, pair.Key, pair.Value.Owner, out int index) || index != pair.Value.Index ||
                    index < baseline.ChartJackets.Length || index >= data.chartIdJacketMaterials.Length ||
                    !string.Equals(data.chartIdJacketMaterials[index].ChartId, pair.Key, StringComparison.Ordinal))
                    throw new InvalidOperationException("Custom chart jacket ownership changed");
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _steps?.Dispose(); _steps = null;
            ReleaseScratch();
        }
        private void ReleaseScratch()
        {
            if (_privateData != null) UnityEngine.Object.Destroy(_privateData);
            _privateData = null;
        }

        private static SongInfo FindTemplateSong(
            SongData data,
            Il2CppReferenceArray<SongInfo> songs)
        {
            for (int i = 0; i < songs.Length; i++)
            {
                SongInfo song = songs[i];
                if (song is null ||
                    song.ChartInfos is null ||
                    song.ChartInfos.Length < 4)
                {
                    continue;
                }
                for (int slot = 0; slot < song.ChartInfos.Length; slot++)
                {
                    SongChartInfo chart = song.ChartInfos[slot];
                    if (chart is not null &&
                        chart.Available &&
                        !string.IsNullOrWhiteSpace(chart.Id) &&
                        HasSongJacket(data, song.Id) &&
                        HasChartJacket(data, chart.Id))
                    {
                        return song;
                    }
                }
            }
            throw new InvalidOperationException(
                "no stock song can serve as a structural template");
        }

        private static bool HasSongJacket(
            SongData data,
            SongId id)
        {
            var entries = data.songIdJacketMaterials;
            for (int i = 0; i < entries.Length; i++)
                if (entries[i].SongId.Value == id.Value)
                    return true;
            return false;
        }

        private static bool HasChartJacket(
            SongData data,
            string chartId)
        {
            var entries = data.chartIdJacketMaterials;
            for (int i = 0; i < entries.Length; i++)
                if (string.Equals(
                        entries[i].ChartId,
                        chartId,
                        StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static SongInfo BuildSong(
            SongInfo template,
            CustomSongPlan song)
        {
            var result = new SongInfo
            {
                Id = new SongId { Value = song.RuntimeSongId },
                BaseName = song.BaseName,
                CharacterIdentifier = template.CharacterIdentifier,
                PreviewStartSeconds = song.PreviewStartFor(
                    song.Charts.Count > 0
                        ? song.Charts[0].Slot
                        : 0),
                PreviewEndSeconds = song.PreviewEndFor(
                    song.Charts.Count > 0
                        ? song.Charts[0].Slot
                        : 0),
                LocalizationToTitleReadingOverride =
                    template.LocalizationToTitleReadingOverride,
                ArtistReadingOverride = template.ArtistReadingOverride,
                GameplayBackground = template.GameplayBackground,
                RewardStyle = template.RewardStyle,
                Copyright = template.Copyright,
            };

            var charts =
                new Il2CppReferenceArray<SongChartInfo>(4);
            for (int slot = 0; slot < charts.Length; slot++)
            {
                charts[slot] = new SongChartInfo
                {
                    Id = string.Empty,
                    Available = false,
                    Difficulty = DifficultyForSlot(slot),
                    DisplayChartDesigner = string.Empty,
                    DisplayJacketDesigner = string.Empty,
                    Rating = 0,
                    LevelSectionIndicator = "?",
                };
            }

            foreach (CustomChartPlan chartPlan in song.Charts)
            {
                int slot = SlotForDifficulty(chartPlan.Difficulty);
                SongChartInfo templateChart =
                    FindTemplateChart(template, slot);
                chartPlan.TemplateParserKey =
                    templateChart.Id + ".spc";
                chartPlan.TemplateChartId = templateChart.Id;
                chartPlan.Song = song;
                charts[slot] = new SongChartInfo
                {
                    Id = chartPlan.LogicalChartKey,
                    Available = true,
                    Difficulty = chartPlan.Difficulty,
                    DisplayChartDesigner = NonEmpty(
                        chartPlan.ChartDesigner(0),
                        templateChart.DisplayChartDesigner),
                    DisplayJacketDesigner = NonEmpty(
                        chartPlan.JacketDesigner(0),
                        templateChart.DisplayJacketDesigner),
                    Rating = chartPlan.Rating,
                    LevelSectionIndicator =
                        chartPlan.LevelSectionIndicator,
                };
            }
            song.TemplateAudioName = template.BaseName;
            result.ChartInfos = charts;
            return result;
        }

        private static string NonEmpty(
            string preferred,
            string fallback)
        {
            if (!string.IsNullOrWhiteSpace(preferred))
                return preferred;
            return fallback ?? string.Empty;
        }

        private static SongChartInfo FindTemplateChart(
            SongInfo template,
            int slot)
        {
            if (slot < template.ChartInfos.Length)
            {
                SongChartInfo exact = template.ChartInfos[slot];
                if (exact is not null &&
                    !string.IsNullOrWhiteSpace(exact.Id))
                {
                    return exact;
                }
            }
            for (int i = 0; i < template.ChartInfos.Length; i++)
            {
                SongChartInfo chart = template.ChartInfos[i];
                if (chart is not null &&
                    !string.IsNullOrWhiteSpace(chart.Id))
                {
                    return chart;
                }
            }
            throw new InvalidOperationException(
                "template song has no named chart");
        }

        private static PackInfo BuildPack(
            CustomPackPlan pack,
            Il2CppStructArray<SongId> songIds)
        {
            return new PackInfo
            {
                Id = new PackId { Value = pack.RuntimePackId },
                Slug = pack.Config.Id,
                SongIds = songIds,
                ExternalURL = string.Empty,
            };
        }

        private static JacketAliasOwnership AppendJackets(
            SongData songData,
            SongInfo templateSong,
            IReadOnlyList<SongInfo> songs,
            CustomLibraryPlan plan, IntPtr targetData)
        {
            SongJacketEntry selectorTemplate =
                FindSongJacket(songData, templateSong.Id);
            var selector = new System.Collections.Generic.List<SongJacketEntry>();
            var charts = new System.Collections.Generic.List<SongDataChartJacketEntry>();
            for (int i = 0; i < songData.songIdJacketMaterials.Length; i++) selector.Add(songData.songIdJacketMaterials[i]);
            for (int i = 0; i < songData.chartIdJacketMaterials.Length; i++) charts.Add(songData.chartIdJacketMaterials[i]);
            var templateBySlot = new SongDataChartJacketEntry[4];
            for (int i = 0; i < 4; i++) templateBySlot[i] = FindChartJacket(charts, FindTemplateSongChartId(templateSong, i));
            var parserByLogicalKey =
                new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase);
            foreach (CustomPackPlan pack in plan.Packs)
            {
                foreach (CustomSongPlan song in pack.Songs)
                {
                    foreach (CustomChartPlan chart in song.Charts)
                    {
                        parserByLogicalKey[chart.LogicalChartKey] =
                            chart.ParserKey;
                    }
                }
            }

            var ownership = new JacketAliasOwnership(targetData);
            var logicalIds = new HashSet<string>(
                parserByLogicalKey.Keys, StringComparer.OrdinalIgnoreCase);
            var parserCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string key in parserByLogicalKey.Values)
            {
                string stem = System.IO.Path.GetFileNameWithoutExtension(key);
                parserCounts.TryGetValue(stem, out int count);
                parserCounts[stem] = count + 1;
            }

            var addedChartIds = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < charts.Count; i++)
                addedChartIds.Add(charts[i].ChartId);

            foreach (SongInfo song in songs)
            {
                ownership.AddSong(song.Id.Value, selector.Count);
                selector.Add(new SongJacketEntry
                {
                    SongId = song.Id,
                    JacketLargeMaterial =
                        selectorTemplate.JacketLargeMaterial,
                    JacketSmallMaterial =
                        selectorTemplate.JacketSmallMaterial,
                });
                foreach (SongChartInfo chart in song.ChartInfos)
                {
                    if (!chart.Available) continue;
                    SongDataChartJacketEntry template = templateBySlot[SlotForDifficulty(chart.Difficulty)];
                    var chartIds = new List<string>
                    {
                        chart.Id,
                    };
                    if (parserByLogicalKey.TryGetValue(
                            chart.Id,
                            out string parserKey))
                    {
                        string parserStem =
                            System.IO.Path.GetFileNameWithoutExtension(
                                parserKey);
                        if (!logicalIds.Contains(parserStem) &&
                            parserCounts[parserStem] == 1 &&
                            !chartIds.Contains(parserStem, StringComparer.OrdinalIgnoreCase))
                        {
                            chartIds.Add(parserStem);
                        }
                    }
                    foreach (string chartId in chartIds)
                    {
                        if (!addedChartIds.Add(chartId))
                        {
                            if (string.Equals(chartId, chart.Id, StringComparison.OrdinalIgnoreCase))
                                throw new InvalidOperationException("logical jacket alias already exists: " + chartId);
                            continue; // Stock aliases are never registered as ours.
                        }
                        ownership.AddChart(chartId, chart.Id, charts.Count);
                        charts.Add(
                            new SongDataChartJacketEntry
                            {
                                ChartId = chartId,
                                JacketLargeMaterial =
                                    template.JacketLargeMaterial,
                                JacketSmallMaterial =
                                    template.JacketSmallMaterial,
                            });
                    }
                }
            }
            songData.songIdJacketMaterials = ToNativeArray(selector);
            songData.chartIdJacketMaterials = ToNativeArray(charts);
            return ownership;
        }

        private static string FindTemplateSongChartId(
            SongInfo song,
            int slot)
        {
            if (slot < song.ChartInfos.Length)
            {
                SongChartInfo chart = song.ChartInfos[slot];
                if (chart is not null &&
                    !string.IsNullOrWhiteSpace(chart.Id))
                {
                    return chart.Id;
                }
            }
            return FindTemplateChart(song, slot).Id;
        }

        private static SongJacketEntry FindSongJacket(
            SongData data,
            SongId id)
        {
            var entries = data.songIdJacketMaterials;
            for (int i = 0; i < entries.Length; i++)
                if (entries[i].SongId.Value == id.Value)
                    return entries[i];
            throw new InvalidOperationException(
                "template song jacket was not found");
        }

        private static SongDataChartJacketEntry FindChartJacket(
            IReadOnlyList<SongDataChartJacketEntry> entries,
            string chartId)
        {
            for (int i = 0; i < entries.Count; i++)
                if (string.Equals(
                        entries[i].ChartId,
                        chartId,
                        StringComparison.OrdinalIgnoreCase))
                    return entries[i];
            throw new InvalidOperationException(
                $"template chart jacket '{chartId}' was not found");
        }

        private static void AssignChartTemplates(
            IReadOnlyList<SongInfo> songs,
            CustomLibraryPlan plan)
        {
            foreach (CustomPackPlan pack in plan.Packs)
            {
                foreach (CustomSongPlan song in pack.Songs)
                {
                    foreach (CustomChartPlan chart in song.Charts)
                    {
                        if (string.IsNullOrWhiteSpace(
                                chart.TemplateParserKey))
                        {
                            throw new InvalidOperationException(
                                $"chart '{chart.LogicalChartKey}' has no " +
                                "template parser key");
                        }
                    }
                }
            }
        }

        private static int SlotForDifficulty(
            ChartDifficultyFlag difficulty) =>
            difficulty switch
            {
                ChartDifficultyFlag.Minimal => 0,
                ChartDifficultyFlag.Evolved => 1,
                ChartDifficultyFlag.Ultimate => 2,
                ChartDifficultyFlag.Forbidden => 3,
                _ => throw new InvalidOperationException(
                    $"unsupported difficulty {(byte)difficulty}"),
            };

        private static ChartDifficultyFlag DifficultyForSlot(
            int slot) =>
            slot switch
            {
                0 => ChartDifficultyFlag.Minimal,
                1 => ChartDifficultyFlag.Evolved,
                2 => ChartDifficultyFlag.Ultimate,
                3 => ChartDifficultyFlag.Forbidden,
                _ => throw new ArgumentOutOfRangeException(
                    nameof(slot)),
            };

        private static Il2CppReferenceArray<T> ToNativeArray<T>(IReadOnlyList<T> source)
            where T : Il2CppSystem.ValueType
        {
            var result = new Il2CppReferenceArray<T>(source.Count);
            for (int i = 0; i < source.Count; i++) result[i] = source[i];
            return result;
        }

        private static Il2CppReferenceArray<T> Append<T>(
            Il2CppReferenceArray<T> source,
            T value)
            where T : Il2CppSystem.ValueType
        {
            source ??= new Il2CppReferenceArray<T>(0);
            var result =
                new Il2CppReferenceArray<T>(source.Length + 1);
            for (int i = 0; i < source.Length; i++)
                result[i] = source[i];
            result[source.Length] = value;
            return result;
        }

    }
}
