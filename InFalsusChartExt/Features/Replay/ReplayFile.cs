using System;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

namespace InFalsusChartExt
{
    internal readonly record struct ReplayFileIdentity(string ChartSha256, string JudgmentSha256);

    // Codec owns the canonical encoding of value-only input for this judgment version.
    internal interface IReplayInputCodec<T> where T : unmanaged
    {
        int PayloadSize { get; }
        bool TryEncode(ReplayInputPhase phase, in T input, Span<byte> payload);
        bool TryDecode(ReplayInputPhase phase, ReadOnlySpan<byte> payload, out T input);
    }

    internal sealed class ReplayFileContent<T> where T : unmanaged
    {
        internal ReadOnlyMemory<byte> GameplayParameters { get; }
        internal ReplayInputTimeline<T> Timeline { get; }

        internal ReplayFileContent(ReadOnlyMemory<byte> gameplayParameters, ReplayInputTimeline<T> timeline)
        {
            GameplayParameters = gameplayParameters;
            Timeline = timeline;
        }
    }

    internal enum ReplayReadStatus
    {
        Success,
        Malformed,
        UnsupportedVersion,
        WrongChart,
        IncompatibleJudgment,
        IncompatibleGameplayParameters,
        Unreadable
    }

    internal static class ReplayFile
    {
        private static ReadOnlySpan<byte> Magic => "IFREPLAY"u8;
        private const ushort Version = 1;
        private const int VersionOffset = 8;
        private const int InputWidthOffset = 10;
        private const int EntryCountOffset = 12;
        private const int ParametersLengthOffset = 16;
        private const int ChartHashOffset = 20;
        private const int JudgmentHashOffset = 52;
        private const int HeaderSize = 84;
        private const int HashSize = 32;
        private const int EntryPrefixSize = sizeof(double) + sizeof(byte);
        private const int MaxEntries = 1_000_000;
        private const int MaxFileBytes = 32 * 1024 * 1024;
        private const int MaxDecodedBytes = 32 * 1024 * 1024;
        private const int MaxParametersBytes = 4096;
        private const int MaxPayloadSize = 64;

        // Write only completed timelines. The caller owns the local directory
        // and chooses the name; an existing replay never gets overwritten.
        internal static void Write<T>(string path, ReplayFileIdentity identity,
            ReadOnlySpan<byte> gameplayParameters, ReplayInputTimeline<T> timeline,
            IReplayInputCodec<T> codec) where T : unmanaged
        {
            path = ReplayPath(path);
            ArgumentNullException.ThrowIfNull(timeline);
            var chart = DecodeSha256(identity.ChartSha256);
            var judgment = DecodeSha256(identity.JudgmentSha256);
            int width = CodecWidth(codec);
            var entries = timeline.Entries;
            if (!TrySize<T>(width, entries.Length, gameplayParameters.Length, out int fileSize))
                throw new InvalidDataException("Replay bounds exceeded.");

            var bytes = new byte[fileSize];
            Magic.CopyTo(bytes);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(VersionOffset), Version);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(InputWidthOffset), (ushort)width);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(EntryCountOffset), entries.Length);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(ParametersLengthOffset), gameplayParameters.Length);
            chart.CopyTo(bytes.AsSpan(ChartHashOffset, HashSize));
            judgment.CopyTo(bytes.AsSpan(JudgmentHashOffset, HashSize));
            gameplayParameters.CopyTo(bytes.AsSpan(HeaderSize));

            var destination = bytes.AsSpan(HeaderSize + gameplayParameters.Length);
            foreach (var entry in entries)
            {
                if (!double.IsFinite(entry.ChartTimeMs) || (uint)entry.Phase > (uint)ReplayInputPhase.GroundEvaluation)
                    throw new InvalidDataException("Replay entry is invalid.");

                BinaryPrimitives.WriteInt64LittleEndian(destination, BitConverter.DoubleToInt64Bits(entry.ChartTimeMs));
                destination[sizeof(double)] = (byte)entry.Phase;
                if (entry.Phase != ReplayInputPhase.SegmentStart &&
                    !codec.TryEncode(entry.Phase, entry.Input, destination.Slice(EntryPrefixSize, width)))
                    throw new InvalidDataException("Replay input could not be encoded.");
                destination = destination[(EntryPrefixSize + width)..];
            }
            SHA256.HashData(bytes.AsSpan(0, fileSize - HashSize)).CopyTo(destination);
            Publish(path, bytes);
        }

        // The envelope checks exact chart and judgment identity. The independent
        // playback entry must still interpret and validate the gameplay parameters.
        internal static ReplayReadStatus Read<T>(string path, ReplayFileIdentity expected,
            IReplayInputCodec<T> codec, out ReplayFileContent<T> content) where T : unmanaged
            => ReadEnvelope(path, expected, codec, out content, out _);

        internal static ReplayReadStatus Import<T>(string source, string destinationDirectory,
            IReplayInputCodec<T> codec, out string importedPath) where T : unmanaged
        {
            importedPath = null;
            source = ReplayPath(source);
            var status = ReadEnvelope(source, null, codec, out _, out var envelope);
            if (status != ReplayReadStatus.Success)
                return status;

            if (string.Equals(Path.GetDirectoryName(source), destinationDirectory, StringComparison.OrdinalIgnoreCase))
            {
                importedPath = source;
                return ReplayReadStatus.Success;
            }

            string name = Path.GetFileNameWithoutExtension(source);
            if (name.Length > 80)
                name = name[..80].TrimEnd('.', ' ');
            string path = Path.Combine(destinationDirectory, name + "-" + Guid.NewGuid().ToString("N") + ".replay");
            Directory.CreateDirectory(destinationDirectory);
            Publish(path, envelope);
            importedPath = path;
            return ReplayReadStatus.Success;
        }

        private static ReplayReadStatus ReadEnvelope<T>(string path, ReplayFileIdentity? expected,
            IReplayInputCodec<T> codec, out ReplayFileContent<T> content, out byte[] envelope) where T : unmanaged
        {
            content = null;
            envelope = null;
            path = ReplayPath(path);
            int expectedWidth = CodecWidth(codec);

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                4096, FileOptions.SequentialScan);
            long length = stream.Length;
            if (length < HeaderSize + HashSize || length > MaxFileBytes)
                return ReplayReadStatus.Malformed;

            Span<byte> header = stackalloc byte[HeaderSize];
            if (!Fill(stream, header) || !header[..Magic.Length].SequenceEqual(Magic))
                return ReplayReadStatus.Malformed;
            if (BinaryPrimitives.ReadUInt16LittleEndian(header[VersionOffset..]) != Version)
                return ReplayReadStatus.UnsupportedVersion;

            int width = BinaryPrimitives.ReadUInt16LittleEndian(header[InputWidthOffset..]);
            int count = BinaryPrimitives.ReadInt32LittleEndian(header[EntryCountOffset..]);
            int parameterLength = BinaryPrimitives.ReadInt32LittleEndian(header[ParametersLengthOffset..]);
            if (!TrySize<T>(width, count, parameterLength, out int fileSize) || length != fileSize)
                return ReplayReadStatus.Malformed;

            var bytes = new byte[fileSize];
            header.CopyTo(bytes);
            if (!Fill(stream, bytes.AsSpan(HeaderSize)) || stream.ReadByte() != -1)
                return ReplayReadStatus.Malformed;

            var body = bytes.AsSpan(0, fileSize - HashSize);
            if (!bytes.AsSpan(body.Length).SequenceEqual(SHA256.HashData(body)))
                return ReplayReadStatus.Malformed;
            if (expected is ReplayFileIdentity identity)
            {
                if (!body.Slice(ChartHashOffset, HashSize).SequenceEqual(DecodeSha256(identity.ChartSha256)))
                    return ReplayReadStatus.WrongChart;
                if (!body.Slice(JudgmentHashOffset, HashSize).SequenceEqual(DecodeSha256(identity.JudgmentSha256)))
                    return ReplayReadStatus.IncompatibleJudgment;
            }
            if (width != expectedWidth)
                return ReplayReadStatus.IncompatibleJudgment;

            var entries = expected.HasValue ? new ReplayInputEntry<T>[count] : null;
            var source = body[(HeaderSize + parameterLength)..];
            for (int i = 0; i < count; i++)
            {
                double chartTimeMs = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(source));
                var phase = (ReplayInputPhase)source[sizeof(double)];
                var payload = source.Slice(EntryPrefixSize, width);
                if (!double.IsFinite(chartTimeMs) || phase > ReplayInputPhase.GroundEvaluation)
                    return ReplayReadStatus.Malformed;

                T input = default;
                if (phase == ReplayInputPhase.SegmentStart ? !AllZero(payload) :
                    !codec.TryDecode(phase, payload, out input))
                    return ReplayReadStatus.Malformed;

                if (entries != null)
                    entries[i] = new ReplayInputEntry<T>(chartTimeMs, phase, input);
                source = source[(EntryPrefixSize + width)..];
            }

            if (entries == null)
                envelope = bytes;
            else
                content = new ReplayFileContent<T>(body.Slice(HeaderSize, parameterLength).ToArray(),
                    ReplayInputTimeline<T>.FromValidatedEntries(entries));
            return ReplayReadStatus.Success;
        }

        internal static int RecordingCapacity<T>(int parameterLength, IReplayInputCodec<T> codec) where T : unmanaged
        {
            if (parameterLength < 0 || parameterLength > MaxParametersBytes)
                throw new ArgumentOutOfRangeException(nameof(parameterLength));

            int payloadWidth = CodecWidth(codec);
            int fileCapacity = (MaxFileBytes - HeaderSize - parameterLength - HashSize) /
                (EntryPrefixSize + payloadWidth);
            int decodedCapacity = MaxDecodedBytes / Unsafe.SizeOf<ReplayInputEntry<T>>();
            return Math.Min(MaxEntries, Math.Min(fileCapacity, decodedCapacity));
        }

        private static bool TrySize<T>(int width, int count, int parameterLength, out int size) where T : unmanaged
        {
            size = 0;
            if (width <= 0 || width > MaxPayloadSize || count < 0 || count > MaxEntries ||
                parameterLength < 0 || parameterLength > MaxParametersBytes ||
                (long)count * Unsafe.SizeOf<ReplayInputEntry<T>>() > MaxDecodedBytes)
                return false;

            long total = HeaderSize + parameterLength + (long)count * (EntryPrefixSize + width) + HashSize;
            if (total > MaxFileBytes)
                return false;
            size = (int)total;
            return true;
        }

        private static int CodecWidth<T>(IReplayInputCodec<T> codec) where T : unmanaged
        {
            ArgumentNullException.ThrowIfNull(codec);
            int width = codec.PayloadSize;
            if (width <= 0 || width > MaxPayloadSize)
                throw new ArgumentOutOfRangeException(nameof(codec), "Replay codec payload width is invalid.");
            return width;
        }

        private static byte[] DecodeSha256(string hash)
        {
            if (hash == null || hash.Length != HashSize * 2)
                throw new ArgumentException("Replay identity requires a SHA-256 digest.", nameof(hash));
            return Convert.FromHexString(hash);
        }

        private static string ReplayPath(string path)
        {
            path = Path.GetFullPath(path);
            if (!string.Equals(Path.GetExtension(path), ".replay", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Replay paths require the .replay extension.", nameof(path));
            return path;
        }

        private static bool Fill(Stream stream, Span<byte> destination)
        {
            while (!destination.IsEmpty)
            {
                int n = stream.Read(destination);
                if (n == 0)
                    return false;
                destination = destination[n..];
            }
            return true;
        }

        private static bool AllZero(ReadOnlySpan<byte> payload)
        {
            foreach (byte part in payload)
                if (part != 0)
                    return false;
            return true;
        }

        private static void Publish(string path, ReadOnlySpan<byte> bytes)
        {
            string temp = Path.Combine(Path.GetDirectoryName(path), "." + Guid.NewGuid().ToString("N") + ".replay.tmp");
            bool ownsTemp = false;
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    ownsTemp = true;
                    stream.Write(bytes);
                    stream.Flush(flushToDisk: true);
                }
                File.Move(temp, path, overwrite: false);
                ownsTemp = false;
            }
            finally
            {
                if (ownsTemp)
                {
                    try { File.Delete(temp); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
    }
}
