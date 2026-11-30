using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace InFalsusChartExt
{
    /// <summary>
    /// Immutable, generation-owned author input mirror. Relative filenames and
    /// parser keys are preserved, so existing resource readers use this generation
    /// without ever lazily falling through to changed author bytes.
    /// </summary>
    internal sealed class CustomLibraryInputSnapshot : IDisposable
    {
        private static readonly object RegistryGate = new();
        private static readonly HashSet<CustomLibraryInputSnapshot> Live = new();
        internal static bool HasUnreleasedRetirement
        { get { lock (RegistryGate) return Live.Any(owner => owner._retired && !owner._deleted); } }
        internal sealed class Input
        {
            internal readonly string Source, Relative, Digest;
            internal readonly long Length;
            internal Input(string source, string relative, string digest, long length)
            { Source = source; Relative = relative; Digest = digest; Length = length; }
        }

        private readonly string _cacheRoot;
        private readonly List<Input> _inputs = new();
        private readonly string[] _missing;
        private CustomLibraryCacheOwner _cacheOwner;
        private int _leases = 1;
        private volatile bool _retired;
        private volatile bool _deleted;
        internal string SourceRoot { get; }
        internal string Root { get; }
        internal long ByteCount { get; private set; }
        internal long MetadataBytes => checked(4608L + 2L * (SourceRoot.Length + Root.Length) +
            _inputs.Sum(i => 128L + 2L * (i.Source.Length + i.Relative.Length + i.Digest.Length)) +
            _missing.Sum(p => 48L + 2L * p.Length));
        internal bool HasExternalLeases => Volatile.Read(ref _leases) > (_retired ? 0 : 1);
        internal bool Deleted => _deleted;
        internal IReadOnlyList<Input> Inputs => _inputs;

        private CustomLibraryInputSnapshot(string sourceRoot, string cacheRoot, string[] missing)
        {
            SourceRoot = Path.GetFullPath(sourceRoot).TrimEnd(Path.DirectorySeparatorChar);
            _cacheRoot = Path.GetFullPath(cacheRoot).TrimEnd(Path.DirectorySeparatorChar);
            if (Inside(SourceRoot, _cacheRoot) || Inside(_cacheRoot, SourceRoot))
                throw new InvalidDataException("Library cache and author root must be separate");
            Root = Path.Combine(_cacheRoot, "generation-" + Guid.NewGuid().ToString("N"));
            _missing = missing;
        }

        internal static CustomLibraryInputSnapshot Capture(string sourceRoot, string cacheRoot,
            IEnumerable<string> files, IEnumerable<string> missing, CancellationToken cancel)
        {
            if (!Directory.Exists(sourceRoot)) throw new DirectoryNotFoundException("Author library root is unavailable");
            var snapshot = new CustomLibraryInputSnapshot(sourceRoot, cacheRoot,
                (missing ?? Array.Empty<string>()).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
            string[] inputs = files.Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToArray();
            long total = 0;
            foreach (string source in inputs)
            {
                cancel.ThrowIfCancellationRequested();
                snapshot.ValidateSourcePath(source);
                total = checked(total + new FileInfo(source).Length);
            }
            snapshot.ValidateCachePath();
            Directory.CreateDirectory(snapshot._cacheRoot);
            CheckResidualBudget(snapshot._cacheRoot);
            long free = new DriveInfo(Path.GetPathRoot(snapshot._cacheRoot)).AvailableFreeSpace;
            const long reserve = (64L + 512L) * 1024 * 1024;
            if (total > free - reserve) throw new IOException("Insufficient disk budget for a complete library snapshot");
            try
            {
                snapshot._cacheOwner = CustomLibraryCacheOwner.Create(snapshot._cacheRoot, snapshot.Root);
                lock (RegistryGate) Live.Add(snapshot);
                byte[] buffer = new byte[1024 * 1024];
                foreach (string source in inputs)
                {
                    cancel.ThrowIfCancellationRequested();
                    snapshot.ValidateSourcePath(source);
                    string relative = Path.GetRelativePath(snapshot.SourceRoot, source);
                    string destination = Path.GetFullPath(Path.Combine(snapshot.Root, relative));
                    if (!Inside(snapshot.Root, destination)) throw new InvalidDataException("Snapshot path escaped its owner");
                    Directory.CreateDirectory(Path.GetDirectoryName(destination));
                    using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read,
                        buffer.Length, FileOptions.SequentialScan);
                    using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                        buffer.Length, FileOptions.SequentialScan);
                    using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    long length = input.Length, copied = 0;
                    while (true)
                    {
                        cancel.ThrowIfCancellationRequested();
                        int read = input.Read(buffer, 0, buffer.Length);
                        if (read == 0) break;
                        hash.AppendData(buffer, 0, read); output.Write(buffer, 0, read); copied += read;
                        if (copied > length) throw new IOException("Author input changed while copying");
                    }
                    if (copied != length) throw new IOException("Author input length changed while copying");
                    output.Flush(true);
                    snapshot._inputs.Add(new Input(source, relative, Convert.ToHexString(hash.GetHashAndReset()), length));
                    snapshot.ByteCount = checked(snapshot.ByteCount + copied);
                }
                snapshot.ValidateSources(cancel);
                return snapshot;
            }
            catch
            {
                snapshot.Dispose();
                throw;
            }
        }

        internal void ValidateSources(CancellationToken cancel)
        {
            byte[] buffer = new byte[1024 * 1024];
            foreach (Input expected in _inputs)
            {
                cancel.ThrowIfCancellationRequested();
                ValidateSourcePath(expected.Source);
                using var stream = new FileStream(expected.Source, FileMode.Open, FileAccess.Read, FileShare.Read,
                    buffer.Length, FileOptions.SequentialScan);
                if (stream.Length != expected.Length) throw new IOException("Author input changed after snapshot");
                using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                int count;
                while ((count = stream.Read(buffer, 0, buffer.Length)) != 0)
                { cancel.ThrowIfCancellationRequested(); hash.AppendData(buffer, 0, count); }
                if (!string.Equals(Convert.ToHexString(hash.GetHashAndReset()), expected.Digest, StringComparison.Ordinal))
                    throw new IOException("Author input content changed after snapshot");
            }
            foreach (string path in _missing)
            {
                cancel.ThrowIfCancellationRequested();
                if (File.Exists(path) || Directory.Exists(path))
                    throw new IOException("Previously missing author input appeared during preparation");
            }
        }

        internal IDisposable Acquire()
        {
            lock (_inputs)
            {
                if (_retired || _deleted) throw new ObjectDisposedException(nameof(CustomLibraryInputSnapshot));
                checked { _leases++; }
                return new Lease(this);
            }
        }

        private sealed class Lease : IDisposable
        {
            private CustomLibraryInputSnapshot _owner;
            internal Lease(CustomLibraryInputSnapshot owner) { _owner = owner; }
            public void Dispose() => Interlocked.Exchange(ref _owner, null)?.Release();
        }

        public void Dispose()
        {
            lock (_inputs)
            {
                if (_retired) return;
                _retired = true;
            }
            Release();
        }

        private void Release()
        {
            lock (_inputs)
            {
                if (_leases <= 0) throw new InvalidOperationException("Library snapshot lease underflow");
                _leases--;
                if (_leases != 0 || !_retired || _deleted) return;
                // Filesystem cleanup has no Unity work and must not delete a
                // complete media library synchronously in a menu/render frame.
                _ = Task.Run(Cleanup);
            }
        }

        private void Cleanup()
        {
                try
                {
                    ValidateCachePath();
                    // The lock is retained until all snapshot leases have been returned.
                    // No owner means creation failed before any author payload was written.
                    _cacheOwner?.Remove(CancellationToken.None);
                    _deleted = true;
                    lock (RegistryGate) Live.Remove(this);
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is InvalidDataException)
                { ChartExtMod.Log.Warning("[CustomReload] Retired cache cleanup deferred to next startup: " + error.Message); }
                finally { _cacheOwner?.Dispose(); }
        }

        private static void CheckResidualBudget(string cacheRoot)
        {
            string[] live;
            lock (RegistryGate) live = Live.Select(owner => owner.Root).ToArray();
            long bytes = 0;
            int paths = 0;
            var pending = new Stack<string>();
            foreach (string file in Directory.EnumerateFiles(cacheRoot))
            {
                if (++paths > 100_000) throw new IOException("Unowned library cache path budget exceeded");
                if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Unowned library cache contains a reparse point");
                bytes = checked(bytes + new FileInfo(file).Length);
                if (bytes > 256L * 1024 * 1024)
                    throw new IOException("Unowned library cache exceeds the 256 MiB residual budget");
            }
            foreach (string directory in Directory.EnumerateDirectories(cacheRoot))
            {
                if (live.Contains(directory, StringComparer.OrdinalIgnoreCase)) continue;
                if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Unowned library cache contains a reparse point");
                pending.Push(directory);
            }
            while (pending.Count != 0)
            {
                foreach (string path in Directory.EnumerateFileSystemEntries(pending.Pop()))
                {
                    if (++paths > 100_000) throw new IOException("Unowned library cache path budget exceeded");
                    FileAttributes attributes = File.GetAttributes(path);
                    if ((attributes & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("Unowned library cache contains a reparse point");
                    if ((attributes & FileAttributes.Directory) != 0) pending.Push(path);
                    else bytes = checked(bytes + new FileInfo(path).Length);
                    if (bytes > 256L * 1024 * 1024)
                        throw new IOException("Unowned library cache exceeds the 256 MiB residual budget");
                }
            }
        }

        private void ValidateSourcePath(string path)
        {
            if (!Inside(SourceRoot, path)) throw new InvalidDataException("Author input escaped its library root");
            ValidateNoLinks(path, SourceRoot);
        }

        private void ValidateCachePath()
        {
            if (Inside(SourceRoot, Root) || !Inside(_cacheRoot, Root))
                throw new InvalidDataException("Invalid library snapshot ownership");
            ValidateNoLinks(_cacheRoot, Path.GetPathRoot(_cacheRoot));
            if (Directory.Exists(Root)) ValidateNoLinks(Root, _cacheRoot);
        }

        private static void ValidateNoLinks(string path, string boundary)
        {
            string current = Path.GetFullPath(path);
            string limit = Path.GetFullPath(boundary).TrimEnd(Path.DirectorySeparatorChar);
            while (true)
            {
                if ((File.Exists(current) || Directory.Exists(current)) &&
                    (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Reparse points are not allowed in a library snapshot");
                if (string.Equals(current.TrimEnd(Path.DirectorySeparatorChar), limit, StringComparison.OrdinalIgnoreCase)) break;
                current = Path.GetDirectoryName(current);
                if (string.IsNullOrEmpty(current)) throw new InvalidDataException("Snapshot boundary was not reached");
            }
        }

        private static bool Inside(string root, string path)
            => string.Equals(root, path, StringComparison.OrdinalIgnoreCase) ||
               path.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                   StringComparison.OrdinalIgnoreCase);
    }
}
