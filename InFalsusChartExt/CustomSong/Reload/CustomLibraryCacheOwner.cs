using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace InFalsusChartExt
{
    /// <summary>Filesystem-only lifetime lock and restart reclamation for explicitly marked input mirrors.</summary>
    internal sealed class CustomLibraryCacheOwner : IDisposable
    {
        private const string Marker = ".ifce-owner-v1";
        private const string LockPrefix = ".ifce-lock-";
        private const string Magic = "IFCE_LIBRARY_CACHE_V1";
        private const string Retired = ".retired-";
        private const int MaximumPaths = 100_000;
        private readonly string _cache, _generation;
        private readonly FileStream _ownership;
        private string _directory;
        private bool _disposed;

        internal sealed class ReclaimResult
        {
            internal int Removed, Busy, Unknown, Failed;
            internal bool HasResidual => Busy != 0 || Unknown != 0 || Failed != 0;
            internal string Summary => "reclaimed=" + Removed + ", locked=" + Busy +
                ", unrecognized=" + Unknown + ", failed=" + Failed;
            internal string UserMessage => Failed != 0 ? "旧曲库缓存清理失败，请检查文件权限或占用后重启" :
                Busy != 0 ? "旧曲库缓存仍被其它进程占用，请关闭其它游戏实例后重启" :
                "存在无法确认归属的旧曲库缓存，请保留日志并处理后重启";
        }

        internal sealed class ReclaimException : IOException
        {
            internal readonly string UserMessage;
            internal ReclaimException(ReclaimResult result, Exception cause)
                : base("Initial cache recovery did not resolve all residuals: " + result.Summary + "; " + cause.Message, cause)
            { UserMessage = result.UserMessage; }
        }

        private CustomLibraryCacheOwner(string cache, string directory, string generation, FileStream ownership)
        { _cache = cache; _directory = directory; _generation = generation; _ownership = ownership; }

        internal static CustomLibraryCacheOwner Create(string cacheRoot, string directory)
        {
            string cache = Canonical(cacheRoot), path = Canonical(directory), generation = Path.GetFileName(path);
            RequireDirect(cache, path);
            if (!IsGeneration(generation)) throw new InvalidDataException("Invalid cache generation identity");
            RequireNoLinks(cache); RequireNoLinks(path);
            if (Directory.Exists(path) || File.Exists(path)) throw new IOException("Cache generation already exists");
            Directory.CreateDirectory(path);
            // Keep the persistent lock outside the directory: Windows can reject renaming
            // a directory with an open descendant even when that descendant shares delete.
            var stream = new FileStream(Path.Combine(cache, LockPrefix + generation), FileMode.CreateNew,
                FileAccess.ReadWrite, FileShare.Delete);
            try
            {
                byte[] data = new UTF8Encoding(false, true).GetBytes(Magic + "\n" + cache + "\n" +
                    generation + "\n" + Guid.NewGuid().ToString("N") + "\n");
                if (data.Length > 16384) throw new InvalidDataException("Cache ownership metadata is too large");
                stream.Write(data); stream.Flush(true);
                using (var marker = new FileStream(Path.Combine(path, Marker), FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                { marker.Write(data); marker.Flush(true); }
                return new CustomLibraryCacheOwner(cache, path, generation, stream);
            }
            catch { stream.Dispose(); throw; }
        }

        internal static ReclaimResult Reclaim(string cacheRoot, CancellationToken cancel)
        {
            string cache = Canonical(cacheRoot);
            var result = new ReclaimResult();
            RequireNoLinks(cache);
            if (!Directory.Exists(cache)) return result;
            // Freeze just the direct candidates, within the same global path budget as traversal.
            var candidates = new List<string>();
            var detachedLocks = new List<string>();
            foreach (string path in Directory.EnumerateFileSystemEntries(cache))
            {
                cancel.ThrowIfCancellationRequested();
                if (candidates.Count + detachedLocks.Count >= MaximumPaths) throw new IOException("Cache recovery path budget exceeded");
                if ((File.GetAttributes(path) & FileAttributes.Directory) != 0) candidates.Add(path);
                else detachedLocks.Add(path);
            }
            int paths = candidates.Count + detachedLocks.Count;
            foreach (string candidate in candidates)
            {
                cancel.ThrowIfCancellationRequested();
                string name = Path.GetFileName(candidate);
                string generation = name.StartsWith(Retired, StringComparison.Ordinal) ? name.Substring(Retired.Length) : name;
                if (!IsGeneration(generation)) { result.Unknown++; continue; }
                FileStream stream = null;
                try
                {
                    RequireDirect(cache, candidate); RequireNoLinks(candidate);
                    string marker = Path.Combine(candidate, Marker);
                    if (!File.Exists(marker)) { result.Unknown++; continue; }
                    RequireNoLinks(marker);
                    string lockPath = Path.Combine(cache, LockPrefix + generation);
                    if (!File.Exists(lockPath)) { result.Unknown++; continue; }
                    RequireNoLinks(lockPath);
                    stream = new FileStream(lockPath, FileMode.Open, FileAccess.ReadWrite, FileShare.Delete);
                    if (!Matches(stream, cache, generation)) { result.Unknown++; continue; }
                    using var owner = new CustomLibraryCacheOwner(cache, candidate, generation, stream);
                    stream = null; // Ownership is held across validation, rename, deletion and cancellation.
                    owner.Remove(cancel, ref paths);
                    result.Removed++;
                }
                catch (FileNotFoundException) { /* Another claimant completed it before this open. */ }
                catch (DirectoryNotFoundException) { }
                catch (IOException error) when ((error.HResult & 0xffff) is 32 or 33) { result.Busy++; }
                catch (IOException) { result.Failed++; }
                catch (InvalidDataException) { result.Failed++; }
                catch (UnauthorizedAccessException) { result.Failed++; }
                catch (System.Security.SecurityException) { result.Failed++; }
                finally { stream?.Dispose(); }
                if (paths > MaximumPaths) throw new IOException("Cache recovery path budget exceeded");
            }
            // A crash after directory deletion may leave only the root-side lock file.
            // Remove it only under the same exclusive lock and full identity checks.
            foreach (string lockPath in detachedLocks)
            {
                cancel.ThrowIfCancellationRequested();
                string name = Path.GetFileName(lockPath);
                if (!name.StartsWith(LockPrefix, StringComparison.Ordinal)) continue;
                string generation = name.Substring(LockPrefix.Length);
                if (!IsGeneration(generation) || Directory.Exists(Path.Combine(cache, generation)) ||
                    Directory.Exists(Path.Combine(cache, Retired + generation))) continue;
                try
                {
                    RequireNoLinks(lockPath);
                    if (!File.Exists(lockPath)) continue;
                    using var stream = new FileStream(lockPath, FileMode.Open, FileAccess.ReadWrite, FileShare.Delete);
                    if (Matches(stream, cache, generation)) File.Delete(lockPath);
                }
                catch (FileNotFoundException) { }
                catch (IOException) { result.Failed++; }
                catch (InvalidDataException) { result.Failed++; }
                catch (UnauthorizedAccessException) { result.Failed++; }
            }
            return result;
        }

        private static bool Matches(FileStream stream, string cache, string generation)
        {
            if (stream.Length == 0 || stream.Length > 16384) return false;
            stream.Position = 0;
            byte[] data = new byte[checked((int)stream.Length)];
            stream.ReadExactlyCompat(data);
            string[] lines;
            try { lines = new UTF8Encoding(false, true).GetString(data).Split('\n'); }
            catch (DecoderFallbackException) { return false; }
            return lines.Length == 5 && lines[0] == Magic &&
                string.Equals(lines[1], cache, StringComparison.OrdinalIgnoreCase) &&
                lines[2] == generation && Guid.TryParseExact(lines[3], "N", out _) && lines[4] == "";
        }

        internal void Remove(CancellationToken cancel)
        { int paths = 0; Remove(cancel, ref paths); }

        private void Remove(CancellationToken cancel, ref int paths)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(CustomLibraryCacheOwner));
            RequireDirect(_cache, _directory); RequireNoLinks(_directory);
            if (!Matches(_ownership, _cache, _generation)) throw new InvalidDataException("Cache owner marker changed");
            string marker = Path.Combine(_directory, Marker);
            RequireNoLinks(marker);
            if (new FileInfo(marker).Length != _ownership.Length ||
                !EqualMarker(File.ReadAllBytes(marker))) throw new InvalidDataException("Cache marker and owner identity differ");
            ValidateTree(_directory, cancel, ref paths);
            string retired = Path.Combine(_cache, Retired + _generation);
            RequireDirect(_cache, retired);
            if (!string.Equals(_directory, retired, StringComparison.OrdinalIgnoreCase))
            {
                if (Directory.Exists(retired) || File.Exists(retired))
                    throw new IOException("Cache retirement target already exists");
                Directory.Move(_directory, retired);
                _directory = retired;
            }
            // Validate after the rename too. The marker remains locked and is deleted last,
            // so a crash during payload deletion leaves a recognizable orphan for the next start.
            DeletePayload(_directory, cancel);
            cancel.ThrowIfCancellationRequested();
            RequireDirect(_cache, _directory); RequireNoLinks(_directory);
            File.Delete(Path.Combine(_directory, Marker));
            Directory.Delete(_directory, false);
            File.Delete(Path.Combine(_cache, LockPrefix + _generation));
            Dispose();
        }

        private bool EqualMarker(byte[] data)
        {
            if (data.Length != _ownership.Length) return false;
            _ownership.Position = 0;
            byte[] expected = new byte[data.Length]; _ownership.ReadExactlyCompat(expected);
            for (int i = 0; i < data.Length; i++) if (data[i] != expected[i]) return false;
            return true;
        }

        private static void ValidateTree(string root, CancellationToken cancel, ref int paths)
        {
            var pending = new Stack<string>(); pending.Push(root);
            while (pending.Count != 0)
            {
                cancel.ThrowIfCancellationRequested();
                string current = pending.Pop();
                RequireInside(root, current); RequireNoLinks(current);
                foreach (string path in Directory.EnumerateFileSystemEntries(current))
                {
                    cancel.ThrowIfCancellationRequested();
                    if (++paths > MaximumPaths) throw new IOException("Cache recovery path budget exceeded");
                    RequireInside(root, path);
                    FileAttributes attributes = File.GetAttributes(path);
                    if ((attributes & FileAttributes.ReparsePoint) != 0)
                        throw new InvalidDataException("Cache recovery refuses a reparse point");
                    if ((attributes & FileAttributes.Directory) != 0) pending.Push(path);
                }
            }
        }

        private static void DeletePayload(string root, CancellationToken cancel)
        {
            var pending = new Stack<(string Path, bool Visited)>(); pending.Push((root, false));
            int paths = 0;
            while (pending.Count != 0)
            {
                cancel.ThrowIfCancellationRequested();
                var item = pending.Pop();
                RequireInside(root, item.Path); RequireNoLinks(item.Path);
                if (item.Visited)
                {
                    if (item.Path != root) Directory.Delete(item.Path, false);
                    continue;
                }
                pending.Push((item.Path, true));
                foreach (string path in Directory.EnumerateFileSystemEntries(item.Path))
                {
                    cancel.ThrowIfCancellationRequested();
                    if (++paths > MaximumPaths) throw new IOException("Cache deletion path budget exceeded");
                    RequireInside(root, path);
                    FileAttributes attributes = File.GetAttributes(path);
                    if ((attributes & FileAttributes.ReparsePoint) != 0)
                        throw new InvalidDataException("Cache deletion refuses a reparse point");
                    if ((attributes & FileAttributes.Directory) != 0) pending.Push((path, false));
                    else if (path != Path.Combine(root, Marker)) File.Delete(path);
                }
            }
        }

        private static string Canonical(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        private static bool IsGeneration(string name) => name.StartsWith("generation-", StringComparison.Ordinal) &&
            name.Length == 43 && Guid.TryParseExact(name.Substring(11), "N", out _);
        private static void RequireDirect(string cache, string path)
        {
            if (!string.Equals(Path.GetDirectoryName(Canonical(path)), cache, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Cache target is not a direct child of its root");
        }
        private static void RequireInside(string root, string path)
        {
            string full = Canonical(path);
            if (!string.Equals(full, root, StringComparison.OrdinalIgnoreCase) &&
                !full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Cache path escaped its claimed directory");
        }
        private static void RequireNoLinks(string path)
        {
            for (string current = Canonical(path); !string.IsNullOrEmpty(current); current = Path.GetDirectoryName(current))
                if ((Directory.Exists(current) || File.Exists(current)) &&
                    (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Cache ownership refuses a reparse point");
        }
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true; _ownership.Dispose();
        }
    }

    internal static class CustomLibraryCacheStreamRead
    {
        internal static void ReadExactlyCompat(this FileStream stream, byte[] data)
        {
            int offset = 0;
            while (offset < data.Length)
            {
                int read = stream.Read(data, offset, data.Length - offset);
                if (read == 0) throw new EndOfStreamException("Cache owner marker ended unexpectedly");
                offset += read;
            }
        }
    }
}
