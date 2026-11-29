using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using InFalsusChartExt.CustomSong.Discovery;

namespace InFalsusChartExt.CustomSong.Config
{

    internal sealed class PackJsonDocument
    {
        internal int SchemaVersion;
        internal string Id;
        internal string[] Titles;
        internal string Artist;
        internal string Description;
        internal string StylePackSlug;
        internal int SortOrder;
        internal Dictionary<string, string[]> Visuals;
    }

}
