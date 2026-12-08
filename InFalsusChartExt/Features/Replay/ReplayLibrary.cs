using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace InFalsusChartExt
{
    internal static class ReplayLibrary
    {
        private const int ListingLimit = 256;
        internal readonly record struct Entry(string Path, string Name, DateTime ModifiedUtc);

        internal static string DirectoryPath => Path.Combine(PluginEnvironment.PluginDataDirectory, "Replays");

        internal static Entry[] List(string directory)
        {
            var latest = new PriorityQueue<Entry, (DateTime, string)>();
            try
            {
                foreach (var file in new DirectoryInfo(directory).EnumerateFiles("*.replay"))
                {
                    if ((file.Attributes & FileAttributes.ReparsePoint) != 0 ||
                        !file.Extension.Equals(".replay", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var entry = new Entry(file.FullName, file.Name, file.LastWriteTimeUtc);
                    var order = (entry.ModifiedUtc, entry.Name);
                    if (latest.Count < ListingLimit)
                        latest.Enqueue(entry, order);
                    else
                        latest.EnqueueDequeue(entry, order);
                }
            }
            catch (DirectoryNotFoundException)
            {
                return Array.Empty<Entry>();
            }

            return latest.UnorderedItems.Select(item => item.Element)
                .OrderByDescending(entry => entry.ModifiedUtc)
                .ThenByDescending(entry => entry.Name, StringComparer.Ordinal).ToArray();
        }

        internal static ReplayReadStatus Import(string source, string directory, out string archived)
        {
            archived = null;
            string path = source?.Trim().Trim('"');
            if (string.IsNullOrEmpty(path) || path.StartsWith(@"\\", StringComparison.Ordinal) ||
                !Path.IsPathFullyQualified(path) || path.Length < 4 || path[1] != ':' ||
                path.IndexOf(':', 2) >= 0 ||
                !string.Equals(Path.GetExtension(path), ".replay", StringComparison.OrdinalIgnoreCase))
                return ReplayReadStatus.Unreadable;

            try
            {
                path = Path.GetFullPath(path);
                if (new DriveInfo(Path.GetPathRoot(path)).DriveType == DriveType.Network ||
                    (File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                    return ReplayReadStatus.Unreadable;
                return ReplayFile.Import(path, directory, ReplayConsumedInputCodec.Instance, out archived);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return ReplayReadStatus.Unreadable;
            }
        }

        internal static string Explain(ReplayReadStatus status) => status switch
        {
            ReplayReadStatus.Malformed => "回放文件损坏或不完整。",
            ReplayReadStatus.UnsupportedVersion => "当前插件不支持此回放格式版本。",
            ReplayReadStatus.WrongChart => "请选择与回放相同的谱面版本和难度。",
            ReplayReadStatus.IncompatibleJudgment => "判定版本或输入格式不兼容。",
            ReplayReadStatus.IncompatibleGameplayParameters => "当前玩法参数与录制时不同。",
            ReplayReadStatus.Unreadable => "无法读取文件或写入回放目录。请使用本地 .replay 文件。",
            _ => string.Empty
        };
    }
}
