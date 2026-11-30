using System;
using System.Collections.Generic;

namespace InFalsusChartExt.CustomSong.Assets
{
    /// <summary>Indices registered by one library installation, never wrapper identity.</summary>
    internal sealed class JacketAliasOwnership
    {
        private readonly IntPtr _data;
        private readonly Dictionary<string, (string Owner, int Index)> _charts =
            new Dictionary<string, (string, int)>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<ushort, int> _songs = new Dictionary<ushort, int>();
        internal int SongCount => _songs.Count;
        internal int ChartCount => _charts.Count;
        internal IReadOnlyDictionary<ushort, int> SongRows => _songs;
        internal IReadOnlyDictionary<string, (string Owner, int Index)> ChartRows => _charts;
        internal JacketAliasOwnership(IntPtr data) { _data = data; }
        internal void AddChart(string alias, string owner, int index)
            => _charts.Add(alias, (owner, index));
        internal void AddSong(ushort song, int index) => _songs.Add(song, index);
        internal bool TryChart(IntPtr data, string alias, string owner, out int index)
        {
            index = -1;
            if (data != _data || !_charts.TryGetValue(alias, out var entry) ||
                !string.Equals(entry.Owner, owner, StringComparison.OrdinalIgnoreCase)) return false;
            index = entry.Index;
            return true;
        }
        internal bool TrySong(IntPtr data, ushort song, out int index)
        {
            index = -1;
            return data == _data && _songs.TryGetValue(song, out index);
        }
    }
}
