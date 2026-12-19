using System;
using System.IO;
using System.Text.Json;
using InFalsusChartExt.CustomSong.Discovery;

namespace InFalsusChartExt.CustomSong.Config
{
    /// <summary>One optional author video reference, resolved within its song directory.</summary>
    internal sealed class CustomAnomalyMedia
    {
        internal readonly string Path;
        internal readonly string Problem;
        internal readonly bool WasMissing;
        internal long ByteCount => 32L + 2L * ((Path?.Length ?? 0) + (Problem?.Length ?? 0));

        private CustomAnomalyMedia(string path, string problem = null, bool wasMissing = false)
        { Path = path; Problem = problem; WasMissing = wasMissing; }

        internal static CustomAnomalyMedia[] ReadSlots(JsonElement root, string directory)
        {
            if (!root.TryGetProperty("anomaly", out JsonElement value) || value.ValueKind == JsonValueKind.Null)
                return null;

            var slots = new CustomAnomalyMedia[CustomSongSchema.DifficultyCount];
            if (value.ValueKind == JsonValueKind.String)
            {
                Array.Fill(slots, Resolve(directory, value.GetString()));
            }
            else if (value.ValueKind == JsonValueKind.Array && value.GetArrayLength() == slots.Length)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    JsonElement slot = value[i];
                    if (slot.ValueKind == JsonValueKind.String) slots[i] = Resolve(directory, slot.GetString());
                    else if (slot.ValueKind != JsonValueKind.Null)
                        slots[i] = Unavailable("anomaly slot must be an MP4 path or null");
                }
            }
            else
            {
                Array.Fill(slots, Unavailable("if.anomaly must be an MP4 path or a four-slot array"));
            }
            return slots;
        }

        internal bool TryGetSnapshotVideo(string snapshotRoot, out string video, out string problem)
        {
            video = null;
            problem = Problem;
            if (problem != null) return false;
            if (string.IsNullOrEmpty(snapshotRoot) ||
                !Path.StartsWith(CustomSongPaths.EnsureTrailingSeparator(snapshotRoot), StringComparison.OrdinalIgnoreCase))
            {
                problem = "anomaly video is unavailable without its library snapshot";
                return false;
            }
            var current = Resolve(snapshotRoot, System.IO.Path.GetRelativePath(snapshotRoot, Path));
            problem = current.Problem;
            if (problem != null) return false;
            video = current.Path;
            return video != null;
        }

        private static CustomAnomalyMedia Resolve(string directory, string relative)
        {
            if (string.IsNullOrWhiteSpace(relative) || relative.Contains(':'))
                return Unavailable("anomaly requires a relative MP4 path");

            try
            {
                string[] segments = relative.Replace('\\', '/').Split('/');
                foreach (string segment in segments)
                    if (segment.Length == 0 || segment.EndsWith('.') || segment.EndsWith(' ') ||
                        segment.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
                        return Unavailable("anomaly path contains an invalid segment");

                if (!string.Equals(System.IO.Path.GetExtension(segments[^1]), ".mp4", StringComparison.OrdinalIgnoreCase))
                    return Unavailable("anomaly requires MP4 media");

                string parent = System.IO.Path.GetFullPath(directory);
                string candidate = System.IO.Path.GetFullPath(System.IO.Path.Combine(parent, System.IO.Path.Combine(segments)));
                if (!candidate.StartsWith(CustomSongPaths.EnsureTrailingSeparator(parent), StringComparison.OrdinalIgnoreCase))
                    return Unavailable("anomaly path escapes its song directory");

                if ((File.GetAttributes(parent) & FileAttributes.ReparsePoint) != 0)
                    return Unavailable("anomaly song directory is a symbolic link");
                for (int i = 0; i < segments.Length; i++)
                {
                    parent = System.IO.Path.Combine(parent, segments[i]);
                    FileAttributes attributes;
                    try { attributes = File.GetAttributes(parent); }
                    catch (FileNotFoundException) { return Missing(candidate); }
                    catch (DirectoryNotFoundException) { return Missing(candidate); }
                    if ((attributes & FileAttributes.ReparsePoint) != 0)
                        return Unavailable("anomaly symbolic links are not allowed");
                    bool isDirectory = (attributes & FileAttributes.Directory) != 0;
                    if (isDirectory != (i < segments.Length - 1))
                        return Unavailable("anomaly path does not name a regular file");
                }
                using (File.OpenRead(candidate)) { }
                return new CustomAnomalyMedia(candidate);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                                          error is ArgumentException || error is NotSupportedException)
            {
                return Unavailable("anomaly file cannot be opened");
            }
        }

        private static CustomAnomalyMedia Missing(string path) => new(path, "anomaly file is missing", wasMissing: true);
        private static CustomAnomalyMedia Unavailable(string reason) => new(null, reason);
    }
}
