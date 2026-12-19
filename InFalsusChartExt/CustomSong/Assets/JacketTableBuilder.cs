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
    internal static class JacketTableBuilder
    {
        internal static (Il2CppReferenceArray<SongJacketEntry> Songs,
            Il2CppReferenceArray<SongDataChartJacketEntry> Charts, JacketAliasOwnership Ownership) Build(
            SongData songData,
            SongInfo templateSong,
            IReadOnlyList<SongInfo> songs,
            CustomLibraryPlan plan, IntPtr targetData, Func<int, string> templateId, bool validateAll)
        {
            SongJacketEntry selectorTemplate =
                FindSongJacket(songData, templateSong.Id);
            var originalSongs = songData.songIdJacketMaterials;
            var originalCharts = songData.chartIdJacketMaterials;
            var selector = new List<SongJacketEntry>(originalSongs.Length + songs.Count);
            var charts = new List<SongDataChartJacketEntry>(originalCharts.Length + songs.Count);
            for (int i = 0; i < originalSongs.Length; i++) selector.Add(originalSongs[i]);
            for (int i = 0; i < originalCharts.Length; i++) charts.Add(originalCharts[i]);
            var templateBySlot = new SongDataChartJacketEntry[4];
            SongDataChartJacketEntry Template(int slot) =>
                templateBySlot[slot] ??= FindChartJacket(charts, templateId(slot));
            if (validateAll)
                for (int i = 0; i < 4; i++) Template(i);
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
                    SongDataChartJacketEntry template = Template(SlotForDifficulty(chart.Difficulty));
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
#if LAYER_CANVAS
                                JacketLargeTexture = songData.FallbackJacketLargeTexture,
#endif
                                JacketLargeMaterial =
                                    template.JacketLargeMaterial,
                                JacketSmallMaterial =
                                    template.JacketSmallMaterial,
                            });
                    }
                }
            }
            return (ToNativeArray(selector), ToNativeArray(charts), ownership);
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

        private static Il2CppReferenceArray<T> ToNativeArray<T>(IReadOnlyList<T> source)
            where T : Il2CppSystem.ValueType
        {
            var result = new Il2CppReferenceArray<T>(source.Count);
            for (int i = 0; i < source.Count; i++) result[i] = source[i];
            return result;
        }

    }
}
