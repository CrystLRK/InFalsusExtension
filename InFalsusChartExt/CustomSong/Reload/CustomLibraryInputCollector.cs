using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using InFalsusChartExt.CustomSong.Config;
using InFalsusChartExt.CustomSong.Discovery;

namespace InFalsusChartExt
{
    /// <summary>Captures only loader-recognized author inputs, never unrelated directories.</summary>
    internal sealed class CustomLibraryInputCollector
    {
        private readonly string _root;
        private readonly HashSet<string> _files = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _missing = new(StringComparer.OrdinalIgnoreCase);
        private readonly CancellationToken _cancel;
        private string[] _layout;
        private StartupLibraryDiscovery _discovery;

        internal CustomLibraryInputCollector(string root, CancellationToken cancel)
        { _root = Path.GetFullPath(root); _cancel = cancel; }

        internal CustomLibraryInputSnapshot Capture(string cacheRoot)
        {
            _layout = ReadMetadataLayout();
            foreach (string path in _layout) Add(path);
            _discovery = new StartupLibraryDiscovery();
            CustomLibraryPlan plan = _discovery.Scan(_root, out _);
            foreach (CustomPackPlan pack in plan.Packs)
            {
                _cancel.ThrowIfCancellationRequested();
                foreach (string[] slots in pack.Visuals.Values) AddAll(slots);
                foreach (CustomSongPlan song in pack.Songs)
                {
                    AddAll(song.AudioPaths); AddAll(song.PreviewPaths);
                    AddAll(song.BackgroundPaths); AddAll(song.JacketLargePaths); AddAll(song.JacketSmallPaths);
                    foreach (CustomChartPlan chart in song.Charts)
                    {
                        Add(chart.SourcePath); Add(chart.BackgroundPath);
                        Add(chart.JacketLargePath); Add(chart.JacketSmallPath);
                        AddAnomaly(chart.AnomalyMedia);
                        string directory = Path.GetDirectoryName(chart.SourcePath);
                        string stem = Path.GetFileNameWithoutExtension(chart.SourcePath);
                        foreach (string name in new[] { stem + ".text.json", stem + ".spc.text.json",
                            Path.GetFileNameWithoutExtension(chart.ParserKey) + ".text.json", chart.ParserKey + ".text.json" })
                            Add(Path.Combine(directory, name));
                        string screen = Path.ChangeExtension(chart.SourcePath, ".screen.json");
                        Add(screen); CollectScreen(screen);
                        Add(Path.ChangeExtension(chart.SourcePath, ".scene.json"));
                    }
                }
            }
            CustomLibraryInputSnapshot snapshot = CustomLibraryInputSnapshot.Capture(
                _root, cacheRoot, _files, _missing, _cancel);
            try
            {
                foreach (var digest in _discovery.ContentDigests)
                {
                    var captured = snapshot.Inputs.FirstOrDefault(i => string.Equals(i.Source,
                        Path.GetFullPath(digest.Key), StringComparison.OrdinalIgnoreCase));
                    if (captured == null || !string.Equals(captured.Digest, digest.Value, StringComparison.OrdinalIgnoreCase))
                        throw new IOException("Configuration changed between discovery and snapshot");
                }
                ValidateLayout();
                return snapshot;
            }
            catch { snapshot.Dispose(); throw; }
        }

        internal void ValidateLayout()
        {
            if (!_layout.SequenceEqual(ReadMetadataLayout(), StringComparer.OrdinalIgnoreCase))
                throw new IOException("Author library metadata layout changed during preparation");
        }

        private string[] ReadMetadataLayout()
        {
            if (!Directory.Exists(_root)) throw new DirectoryNotFoundException("Author chart root is unavailable");
            var result = new List<string>();
            foreach (string pack in Directory.EnumerateDirectories(_root))
            {
                _cancel.ThrowIfCancellationRequested();
                if (Path.GetFileName(pack).StartsWith(".", StringComparison.Ordinal)) continue;
                RejectLink(pack);
                string config = Path.Combine(pack, IfConfigReader.PackFileName);
                if (!File.Exists(config)) continue;
                result.Add(config);
                foreach (string song in Directory.EnumerateDirectories(pack))
                {
                    if (Path.GetFileName(song).StartsWith(".", StringComparison.Ordinal)) continue;
                    RejectLink(song);
                    string path = Path.Combine(song, IfConfigReader.IfFileName);
                    if (File.Exists(path)) result.Add(path);
                }
            }
            return result.OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        private void AddAll(IEnumerable<string> paths)
        { if (paths != null) foreach (string path in paths) Add(path); }

        private void AddAnomaly(CustomAnomalyMedia media)
        {
            _cancel.ThrowIfCancellationRequested();
            if (media?.Path == null) return;
            if (media.WasMissing) _missing.Add(media.Path);
            else Add(media.Path);
        }

        private void Add(string path)
        {
            _cancel.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(path)) return;
            path = Path.GetFullPath(path);
            if (!path.StartsWith(_root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Library input is outside the author root");
            if (File.Exists(path)) _files.Add(path); else _missing.Add(path);
        }

        private static void RejectLink(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Library directory is a reparse point");
        }

        private void CollectScreen(string file)
        {
            if (!File.Exists(file) || new FileInfo(file).Length > 1024 * 1024) return;
            // A malformed nonessential manifest remains a normal effect failure.
            // System IO/cancellation errors propagate and cannot publish an incomplete snapshot.
            try
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(file));
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("schema", out var schema) ||
                    schema.ValueKind != JsonValueKind.String || schema.GetString() != "ifce.screen-resources.1" ||
                    !root.TryGetProperty("images", out var images) || images.ValueKind != JsonValueKind.Object) return;
                string directory = Path.GetDirectoryName(Path.GetFullPath(file));
                int count = 0;
                foreach (var image in images.EnumerateObject())
                {
                    _cancel.ThrowIfCancellationRequested();
                    if (++count > 32) return;
                    if (image.Value.ValueKind != JsonValueKind.Object ||
                        !image.Value.TryGetProperty("path", out var value) || value.ValueKind != JsonValueKind.String) continue;
                    string relative = value.GetString();
                    if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative) || relative.Contains(':')) continue;
                    string normalized = relative.Replace('\\', '/');
                    if (normalized.Split('/').Any(p => p.Length == 0 || p == "." || p == "..")) continue;
                    string path = Path.GetFullPath(Path.Combine(directory, normalized));
                    if (!path.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
                    string extension = Path.GetExtension(path).ToLowerInvariant();
                    if (extension != ".png" && extension != ".jpg" && extension != ".jpeg") continue;
                    Add(path);
                }
            }
            catch (JsonException) { }
        }
    }
}
