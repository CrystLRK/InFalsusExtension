using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Data;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Data;
#endif
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace InFalsusChartExt
{
    /// <summary>Independent complete fresh-container copy of SongData._yOA and PackData._SkA.</summary>
    internal sealed class CustomLibraryNativeCaches
    {
        private readonly Il2CppSystem.Collections.Generic.Dictionary<SongId,
            Il2CppSystem.ValueTuple<AssetReferenceT<Material>, AssetReferenceT<Material>>> _song = new();
        private readonly Il2CppSystem.Collections.Generic.Dictionary<string,
            Il2CppSystem.ValueTuple<AssetReferenceT<Material>, AssetReferenceT<Material>>> _chart = new();
        private readonly Il2CppSystem.Collections.Generic.Dictionary<string, SongId> _names = new();
        private readonly Il2CppSystem.Collections.Generic.Dictionary<SongId, PackId> _packs = new();
        private Il2CppReferenceArray<SongInfo> _selectable;
        private Il2CppSystem.Collections.BitArray _hidden;

        // Fresh containers eliminate the original same-count/nonempty reuse branches.
        internal IEnumerable<int> Prepare(CustomLibraryNativeCandidate candidate)
        {
            foreach (SongJacketEntry entry in candidate.SongJackets)
            {
                _song.Add(entry.SongId, Pair(entry.JacketLargeMaterial, entry.JacketSmallMaterial));
                yield return 0;
            }
            foreach (SongDataChartJacketEntry entry in candidate.ChartJackets)
            {
                _chart.Add(entry.ChartId, Pair(entry.JacketLargeMaterial, entry.JacketSmallMaterial));
                yield return 0;
            }
            _hidden = new Il2CppSystem.Collections.BitArray(candidate.Songs.Length, false);
            var available = new List<SongInfo>();
            for (int i = 0; i < candidate.Songs.Length; i++)
            {
                SongInfo song = candidate.Songs[i];
                if (song.Id.Value != SongId.Invalid.Value)
                {
                    _names.Add(song.BaseName, song.Id);
                    // Current native literal 0x1831891C8 is "tutorial" and the
                    // actual call is String.StartsWith(string), not whitespace.
                    bool hidden = song.BaseName.StartsWith("tutorial", StringComparison.CurrentCulture);
                    _hidden[i] = hidden;
                    if (!hidden) available.Add(song);
                }
                if ((i & 63) == 63) yield return 0;
            }
            _selectable = new Il2CppReferenceArray<SongInfo>(available.Count);
            for (int i = 0; i < available.Count; i++)
            { _selectable[i] = available[i]; if ((i & 127) == 127) yield return 0; }
            foreach (PackInfo pack in candidate.Packs)
            {
                if (pack.SongIds == null) continue;
                foreach (SongId song in pack.SongIds) _packs[song] = pack.Id;
                yield return 0;
            }
        }

        internal void Publish(SongData songs, PackData packs, CustomLibraryNativeState state)
        {
            if (_selectable == null || _hidden == null)
                throw new InvalidOperationException("Custom library caches are incomplete");
            state.Write(songs, "IfceLookup0063", _song); state.Write(songs, "IfceLookup0064", _chart);
            state.Write(songs, "IfceLookup0098", _names); state.Write(songs, "IfceLookup0099", _selectable);
            state.Write(songs, "IfceLookup0100", _hidden); state.Write(packs, "IfceLookup0101", _packs);
        }

        private static Il2CppSystem.ValueTuple<AssetReferenceT<Material>, AssetReferenceT<Material>> Pair(
            AssetReferenceT<Material> large, AssetReferenceT<Material> small) =>
            new() { Item1 = large, Item2 = small };
    }
}
