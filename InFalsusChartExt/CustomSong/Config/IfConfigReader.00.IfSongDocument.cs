using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using InFalsusChartExt.CustomSong.Discovery;

namespace InFalsusChartExt.CustomSong.Config
{
    internal sealed class IfSongDocument
    {
        internal string Id;
        internal string[] Titles;
        internal string[] Composers;
        internal string[] Illustrators;
        internal string[] AudioPaths;
        internal string[] PreviewPaths;
        internal float[] PreviewStarts;
        internal float[] PreviewEnds;
        internal string[] BackgroundPaths;
        internal CustomAnomalyMedia[] AnomalyMedia;
        internal string[] JacketLargePaths;
        internal string[] JacketSmallPaths;
        internal string[] ChartPaths;
        internal int[] Ratings;
        internal string[] LevelSections;
        internal string[][] ChartDesigners;
        internal string[][] JacketDesigners;
        internal DifficultyAppearance[] DifficultyStyles;
    }

}
