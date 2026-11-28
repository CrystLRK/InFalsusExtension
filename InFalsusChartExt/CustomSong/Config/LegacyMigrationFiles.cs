using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

namespace InFalsusChartExt.CustomSong.Config
{
    // Only the migration's managed file transaction owns these snapshots.
    internal sealed class LegacyMigrationSnapshot
    {
        public List<string> Directories { get; set; } = new List<string>();
        public List<LegacyMigrationFile> Files { get; set; } = new List<LegacyMigrationFile>();

        internal static LegacyMigrationSnapshot Capture(string root)
        {
            LegacyMigrationFiles.CheckPath(root);
            if (!Directory.Exists(root)) throw new DirectoryNotFoundException(root);
            var result = new LegacyMigrationSnapshot();
            void Visit(string directory)
            {
                LegacyMigrationFiles.CheckPath(directory);
                foreach (string path in Directory.EnumerateFileSystemEntries(directory)
                             .OrderBy(x => x, StringComparer.Ordinal))
                {
                    LegacyMigrationFiles.CheckPath(path);
                    string relative = Path.GetRelativePath(root, path).Replace('\\', '/');
                    if (Directory.Exists(path))
                    {
                        result.Directories.Add(relative);
                        Visit(path);
                    }
                    else result.Files.Add(LegacyMigrationFile.Read(path, relative));
                }
            }
            Visit(root);
            return result;
        }

        internal void Validate()
        {
            if (Directories == null || Files == null) throw new InvalidDataException("missing manifest");
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string directory in Directories)
            {
                LegacyMigrationFiles.CheckRelative(directory);
                if (!names.Add(directory)) throw new InvalidDataException("duplicate manifest path");
            }
            foreach (LegacyMigrationFile file in Files)
            {
                if (file == null) throw new InvalidDataException("null manifest entry");
                LegacyMigrationFiles.CheckRelative(file.Path);
                if (file.Length < 0 || file.Sha256 == null || file.Sha256.Length != 64 ||
                    file.Sha256.Any(c => !Uri.IsHexDigit(c)) || !names.Add(file.Path))
                    throw new InvalidDataException("invalid manifest entry");
            }
        }

        internal bool Same(LegacyMigrationSnapshot other) =>
            Directories.OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(
                other.Directories.OrderBy(x => x, StringComparer.Ordinal), StringComparer.Ordinal) &&
            Files.Count == other.Files.Count && Contains(other);

        // Used only for interrupted cleanup, where missing original files are expected.
        internal bool Contains(LegacyMigrationSnapshot remaining)
        {
            var files = new Dictionary<string, LegacyMigrationFile>(StringComparer.Ordinal);
            foreach (LegacyMigrationFile item in Files) files.Add(item.Path, item);
            var directories = new HashSet<string>(Directories, StringComparer.Ordinal);
            return remaining.Directories.All(directories.Contains) && remaining.Files.All(x =>
                files.TryGetValue(x.Path, out LegacyMigrationFile original) && original.Same(x));
        }

        internal void CopyTo(string source, string target)
        {
            if (Directory.Exists(target) || File.Exists(target))
                throw new IOException("staging already exists");
            LegacyMigrationFiles.CheckPath(target);
            Directory.CreateDirectory(target);
            foreach (string directory in Directories)
                Directory.CreateDirectory(LegacyMigrationFiles.Child(target, directory));
            foreach (LegacyMigrationFile file in Files)
            {
                string input = LegacyMigrationFiles.Child(source, file.Path);
                string output = LegacyMigrationFiles.Child(target, file.Path);
                using (var reader = new FileStream(input, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var writer = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    reader.CopyTo(writer);
                    writer.Flush(true);
                }
            }
            if (!Same(Capture(target)) || !Same(Capture(source)))
                throw new IOException("source changed while copying");
        }

        internal void DeleteRemaining(string root, Action<string> checkpoint = null)
        {
            Validate();
            LegacyMigrationSnapshot remaining = Capture(root);
            if (!Contains(remaining)) throw new IOException("cleanup tree changed; preserved");
            foreach (LegacyMigrationFile file in remaining.Files)
            {
                string path = LegacyMigrationFiles.Child(root, file.Path);
                if (!file.Same(LegacyMigrationFile.Read(path, file.Path)))
                    throw new IOException("cleanup file changed; preserved");
                File.Delete(path);
                checkpoint?.Invoke("file-deleted");
            }
            foreach (string directory in remaining.Directories.OrderByDescending(x => x.Length))
                Directory.Delete(LegacyMigrationFiles.Child(root, directory), false);
            LegacyMigrationFiles.CheckPath(root);
            Directory.Delete(root, false);
        }
    }

    internal sealed class LegacyMigrationFile
    {
        public string Path { get; set; }
        public long Length { get; set; }
        public string Sha256 { get; set; }
        internal bool Same(LegacyMigrationFile other) => Path == other.Path &&
            Length == other.Length && Sha256 == other.Sha256;
        internal static LegacyMigrationFile Read(string path, string relative)
        {
            LegacyMigrationFiles.CheckPath(path);
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var hash = SHA256.Create();
            return new LegacyMigrationFile { Path = relative, Length = stream.Length,
                Sha256 = Convert.ToHexString(hash.ComputeHash(stream)) };
        }
    }

    internal static class LegacyMigrationFiles
    {
        internal static void CheckRelative(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || System.IO.Path.IsPathRooted(path) ||
                path.Contains(':') || path.Contains('\\') || path.Split('/').Any(x =>
                    x == "" || x == "." || x == ".." || x.EndsWith(' ') || x.EndsWith('.') ||
                    x.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0))
                throw new InvalidDataException("unsafe migration relative path");
        }

        internal static string Child(string root, string relative)
        {
            CheckRelative(relative);
            string canonical = System.IO.Path.GetFullPath(root).TrimEnd(
                System.IO.Path.DirectorySeparatorChar) + System.IO.Path.DirectorySeparatorChar;
            string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(root, relative));
            if (!path.StartsWith(canonical, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("migration path escaped root");
            CheckPath(path);
            return path;
        }

        internal static void CheckPath(string path)
        {
            string current = System.IO.Path.GetFullPath(path);
            while (!string.IsNullOrEmpty(current))
            {
                // GetAttributes also detects dangling reparse entries, unlike Exists.
                try
                {
                    if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("migration refuses reparse point: " + current);
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
                current = System.IO.Path.GetDirectoryName(current);
            }
        }

        internal static void Save<T>(string path, T value)
        {
            CheckPath(path);
            string temporary = path + ".tmp";
            CheckPath(temporary);
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value);
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(true);
            }
            File.Move(temporary, path, true);
            if (!File.ReadAllBytes(path).SequenceEqual(bytes))
                throw new IOException("migration receipt readback failed");
        }
    }
}
