using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;

namespace InFalsusChartExt
{
    // All final names come from the fixed role table, never from the manifest.
    internal sealed class PortraitFiles
    {
        private const string Placeholder = "B490DA123DEF22B8BCF28E4AE26602618F8F7FE214C21BDBC6D90936903D6EDA";
        private const int MaxFileBytes = 80 * 1024 * 1024;
        private readonly string _directory;
        private readonly string _manifest;
        private readonly string _build;
        private readonly Dictionary<string, Original> _entries = new();

        private sealed class Original
        {
            public int Version { get; set; }
            public string Build { get; set; }
            public int Width { get; set; }
            public int Height { get; set; }
            public string Hash { get; set; }
            public bool Migrated { get; set; }
        }
        internal enum Action { Original, Replace, Export, Migrate, Check }
        internal readonly record struct Job(string Role, int Width, int Height, Action Kind);

        internal PortraitFiles(string directory, string build)
        {
            _directory = directory;
            _manifest = Path.Combine(directory, ".ifce-originals.json");
            _build = build;
            if (!Exists(_manifest)) return;
            try
            {
                using var file = Open(_manifest);
                if (file.Length > 16384) return;
                var entries = JsonSerializer.Deserialize<Dictionary<string, Original>>(file);
                if (entries == null) return;
                foreach (var pair in entries)
                {
                    var item = pair.Value;
                    if (item?.Version == 1 && item.Build == _build && item.Hash?.Length == 64 &&
                        pair.Key.Length <= 8 && _entries.Count < 5 && System.Linq.Enumerable.All(item.Hash, Uri.IsHexDigit))
                        _entries.Add(pair.Key, item);
                }
            }
            catch (JsonException) { /* Recover references from the original materials. */ }
        }

        private static bool Exists(string path)
        {
            try
            {
                if ((File.GetAttributes(path) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0)
                    throw new IOException("expected an ordinary portrait file");
                return true;
            }
            catch (FileNotFoundException) { return false; }
        }

        private static FileStream Open(string path) => new(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        private static string Hash(Stream stream)
        {
            using var sha = SHA256.Create();
            return Convert.ToHexString(sha.ComputeHash(stream));
        }
        private string PathFor(string role) => Path.Combine(_directory, role + ".png");

        internal Action Inspect(string role, int width, int height, out byte[] replacement, bool loadReplacement = true)
        {
            replacement = null;
            string path = PathFor(role);
            if (!Exists(path)) return Action.Export;
            using var stream = Open(path);
            if (stream.Length < 45 || stream.Length > MaxFileBytes)
                throw new InvalidDataException("invalid portrait file size");
            _entries.TryGetValue(role, out var original);
            var hash = Hash(stream);
            if (role == "Nia" && original?.Migrated != true && hash == Placeholder)
                return Action.Migrate;
            if (original == null || original.Width != width || original.Height != height)
                return Action.Check;
            if (original.Hash == hash) return Action.Original;
            if (!loadReplacement) return Action.Replace;
            stream.Position = 0;
            replacement = new byte[(int)stream.Length];
            for (int offset = 0; offset < replacement.Length;)
            {
                int count = stream.Read(replacement, offset, replacement.Length - offset);
                if (count == 0) throw new EndOfStreamException();
                offset += count;
            }
            return Action.Replace;
        }

        // Only the active startup batch on the main thread can publish a worker's output.
        internal void Publish(Job job, string temp, string hash)
        {
            if (!Exists(temp)) throw new FileNotFoundException("portrait output missing");
            string path = PathFor(job.Role);
            bool migrate = job.Kind == Action.Migrate;
            if (migrate && Exists(path))
            {
                using var current = Open(path);
                migrate = current.Length == 1422575 && Hash(current) == Placeholder;
            }
            else migrate = false;

            Save(job, hash, !migrate);
            if (!Exists(path)) File.Move(temp, path);
            else if (migrate)
            {
                // Refuse to overwrite an edit made while the worker was encoding.
                using (var guard = Open(path))
                    if (guard.Length != 1422575 || Hash(guard) != Placeholder) return;
                File.Move(temp, path, true);
            }
            if (migrate) Save(job, hash, true);
        }

        private void Save(Job job, string hash, bool migrated)
        {
            var entry = new Original
            {
                Version = 1, Build = _build, Width = job.Width, Height = job.Height,
                Hash = hash, Migrated = migrated,
            };
            var next = new Dictionary<string, Original>(_entries) { [job.Role] = entry };
            string temp = TemporaryPath();
            try
            {
                using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    JsonSerializer.Serialize(file, next);
                File.Move(temp, _manifest, Exists(_manifest));
                _entries[job.Role] = entry;
            }
            finally { Discard(temp); }
        }

        internal string TemporaryPath() => Path.Combine(_directory, ".ifce-" + Guid.NewGuid().ToString("N") + ".tmp");

        internal static void Discard(string temp)
        {
            try { if (temp != null && Exists(temp)) File.Delete(temp); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // Called off-thread with a private managed copy of bottom-up RGBA.
        internal static string Encode(string path, Job job, byte[] pixels, CancellationToken stop)
        {
            int stride = checked(job.Width * 4);
            if (pixels.Length != checked(stride * job.Height)) throw new InvalidDataException("incomplete readback");
            stop.ThrowIfCancellationRequested();
            using var file = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
            file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var header = new byte[13];
            BinaryPrimitives.WriteInt32BigEndian(header, job.Width);
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), job.Height);
            header[8] = 8;
            header[9] = 6;
            Chunk(file, 0x49484452, header);
            using var buffer = new MemoryStream(128 * 1024);
            using (var zlib = new ZLibStream(buffer, CompressionLevel.Fastest, true))
            {
                for (int row = job.Height - 1; row >= 0; row--)
                {
                    stop.ThrowIfCancellationRequested();
                    zlib.WriteByte(0);
                    zlib.Write(pixels, row * stride, stride);
                    if (buffer.Length >= 65536)
                    {
                        Chunk(file, 0x49444154, buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
                        buffer.SetLength(0);
                    }
                }
            }
            if (buffer.Length > 0)
                Chunk(file, 0x49444154, buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
            Chunk(file, 0x49454E44, ReadOnlySpan<byte>.Empty);
            file.Position = 0;
            return Hash(file);
        }

        private static readonly uint[] CrcTable = CreateCrcTable();
        private static uint[] CreateCrcTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < table.Length; i++)
            {
                uint v = i;
                for (int bit = 0; bit < 8; bit++)
                    v = (v >> 1) ^ ((v & 1) == 0 ? 0u : 0xEDB88320u);
                table[i] = v;
            }
            return table;
        }

        private static void Chunk(Stream file, uint type, ReadOnlySpan<byte> data)
        {
            Span<byte> prefix = stackalloc byte[8];
            BinaryPrimitives.WriteInt32BigEndian(prefix, data.Length);
            BinaryPrimitives.WriteUInt32BigEndian(prefix[4..], type);
            file.Write(prefix);
            file.Write(data);
            uint crc = uint.MaxValue;
            foreach (byte b in prefix[4..]) crc = CrcTable[(byte)(crc ^ b)] ^ (crc >> 8);
            foreach (byte b in data) crc = CrcTable[(byte)(crc ^ b)] ^ (crc >> 8);
            BinaryPrimitives.WriteUInt32BigEndian(prefix, ~crc);
            file.Write(prefix[..4]);
        }
    }
}
