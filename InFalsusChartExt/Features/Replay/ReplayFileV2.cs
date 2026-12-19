using System;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace InFalsusChartExt
{
    internal enum ReplaySongSource : byte
    {
        Official,
        Custom
    }

    internal enum ReplayRecordedEventKind : byte
    {
        Anchor,
        GroundDown,
        GroundUp,
        PointerDelta,
        SkynoteAction,
        Evaluate,
        Complete,
        GroundFlags,
        GroundClockRefresh
    }

    internal readonly record struct ReplayRecordedEvent(
        ReplayRecordedEventKind Kind, double ChartTimeMs, double InputTimeSeconds, ulong Data)
    {
        internal float Horizontal => BitConverter.UInt32BitsToSingle((uint)Data);
        internal float LimitedCursor => BitConverter.UInt32BitsToSingle((uint)(Data >> 32));
        internal double GroundTimeSeconds => BitConverter.UInt64BitsToDouble(Data);

        internal static ReplayRecordedEvent Anchor(double chartTimeMs, double inputTime, float raw, float limited)
            => new(ReplayRecordedEventKind.Anchor, chartTimeMs, inputTime,
                BitConverter.SingleToUInt32Bits(raw) | ((ulong)BitConverter.SingleToUInt32Bits(limited) << 32));

        internal static ReplayRecordedEvent Move(double chartTimeMs, double inputTime, float delta)
            => new(ReplayRecordedEventKind.PointerDelta, chartTimeMs, inputTime,
                BitConverter.SingleToUInt32Bits(delta));

        internal static ReplayRecordedEvent Evaluate(double chartTimeMs, double inputTime, double groundTime)
            => new(ReplayRecordedEventKind.Evaluate, chartTimeMs, inputTime, BitConverter.DoubleToUInt64Bits(groundTime));

        internal bool IsValid()
        {
            if (!double.IsFinite(ChartTimeMs) || !double.IsFinite(InputTimeSeconds))
                return false;

            return Kind switch
            {
                ReplayRecordedEventKind.Anchor =>
                    float.IsFinite(Horizontal) && LimitedCursor is >= 0f and <= 1f,
                ReplayRecordedEventKind.GroundDown or ReplayRecordedEventKind.GroundUp or
                    ReplayRecordedEventKind.GroundClockRefresh => Data < 6,
                ReplayRecordedEventKind.GroundFlags => Data <= 0xfff,
                ReplayRecordedEventKind.PointerDelta => (Data >> 32) == 0 && float.IsFinite(Horizontal),
                ReplayRecordedEventKind.SkynoteAction or ReplayRecordedEventKind.Complete => Data == 0,
                ReplayRecordedEventKind.Evaluate => double.IsFinite(GroundTimeSeconds),
                _ => false
            };
        }
    }

    internal readonly record struct ReplayTarget(
        ReplaySongSource Source, string SongId, byte DifficultySlot, ReplayFileIdentity Version);

    internal readonly record struct ReplayJudgments(
        ushort None, ushort Miss, ushort NearEarly, ushort NearLate,
        ushort PerfectEarly, ushort PerfectLate, ushort Shiny)
    {
        internal const int Width = 14;

        internal void Write(Span<byte> bytes)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes, None);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes[2..], Miss);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes[4..], NearEarly);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes[6..], NearLate);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes[8..], PerfectEarly);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes[10..], PerfectLate);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes[12..], Shiny);
        }

        internal static ReplayJudgments Read(ReadOnlySpan<byte> bytes) => new(
            BinaryPrimitives.ReadUInt16LittleEndian(bytes),
            BinaryPrimitives.ReadUInt16LittleEndian(bytes[2..]),
            BinaryPrimitives.ReadUInt16LittleEndian(bytes[4..]),
            BinaryPrimitives.ReadUInt16LittleEndian(bytes[6..]),
            BinaryPrimitives.ReadUInt16LittleEndian(bytes[8..]),
            BinaryPrimitives.ReadUInt16LittleEndian(bytes[10..]),
            BinaryPrimitives.ReadUInt16LittleEndian(bytes[12..]));
    }

    internal readonly record struct ReplayResultSummary(
        ulong Score, ushort MaxCombo, byte Lamp, byte Clear, short Pace,
        ReplayJudgments Tap, ReplayJudgments Hold, ReplayJudgments SkyArea, ReplayJudgments Flick)
    {
        internal const int Width = 14 + 4 * ReplayJudgments.Width;
        internal bool IsValid() => Lamp <= 2 && Clear <= 4;

        internal void Write(Span<byte> bytes)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(bytes, Score);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes[8..], MaxCombo);
            bytes[10] = Lamp;
            bytes[11] = Clear;
            BinaryPrimitives.WriteInt16LittleEndian(bytes[12..], Pace);
            Tap.Write(bytes[14..]);
            Hold.Write(bytes[28..]);
            SkyArea.Write(bytes[42..]);
            Flick.Write(bytes[56..]);
        }

        internal static ReplayResultSummary Read(ReadOnlySpan<byte> bytes) => new(
            BinaryPrimitives.ReadUInt64LittleEndian(bytes),
            BinaryPrimitives.ReadUInt16LittleEndian(bytes[8..]), bytes[10], bytes[11],
            BinaryPrimitives.ReadInt16LittleEndian(bytes[12..]), ReplayJudgments.Read(bytes[14..]),
            ReplayJudgments.Read(bytes[28..]), ReplayJudgments.Read(bytes[42..]), ReplayJudgments.Read(bytes[56..]));
    }

    internal sealed class ReplayRecordedGame
    {
        internal ReplayRecordedGame(ReplayTarget target, ReadOnlyMemory<byte> gameplayParameters,
            ReadOnlyMemory<ReplayRecordedEvent> events, ReplayResultSummary result)
        {
            Target = target;
            GameplayParameters = gameplayParameters;
            Events = events;
            Result = result;
        }

        internal ReplayTarget Target { get; }
        internal ReadOnlyMemory<byte> GameplayParameters { get; }
        internal ReadOnlyMemory<ReplayRecordedEvent> Events { get; }
        internal ReplayResultSummary Result { get; }

        internal ReplayReadStatus Compare(ReplayTarget expected, ReadOnlySpan<byte> parameters)
        {
            if (Target.Source != expected.Source || Target.DifficultySlot != expected.DifficultySlot ||
                !string.Equals(Target.SongId, expected.SongId, StringComparison.Ordinal) ||
                !string.Equals(Target.Version.ChartSha256, expected.Version.ChartSha256, StringComparison.OrdinalIgnoreCase))
                return ReplayReadStatus.WrongChart;
            if (!string.Equals(Target.Version.JudgmentSha256, expected.Version.JudgmentSha256, StringComparison.OrdinalIgnoreCase))
                return ReplayReadStatus.IncompatibleJudgment;
            return GameplayParameters.Span.SequenceEqual(parameters)
                ? ReplayReadStatus.Success : ReplayReadStatus.IncompatibleGameplayParameters;
        }
    }

    internal static partial class ReplayFile
    {
        private const ushort VersionTwo = 2;
        private const int VersionTwoHeaderSize = 88;
        private const int VersionTwoEntrySize = 25;
        private static readonly UTF8Encoding ReplayUtf8 = new(false, true);

        internal static int VersionTwoRecordingCapacity(in ReplayTarget target, int parameterLength)
        {
            if (!ValidTarget(target) || parameterLength < 0 || parameterLength > MaxParametersBytes)
                return 0;
            int idLength = ReplayUtf8.GetByteCount(target.SongId);
            if (idLength > ushort.MaxValue)
                return 0;
            int fileCapacity = (MaxFileBytes - VersionTwoHeaderSize - idLength - parameterLength -
                ReplayResultSummary.Width - HashSize) / VersionTwoEntrySize;
            return Math.Min(MaxEntries, Math.Min(fileCapacity, MaxDecodedBytes / Unsafe.SizeOf<ReplayRecordedEvent>()));
        }

        internal static ReplayReadStatus ReadVersionTwo(string path, out ReplayRecordedGame game)
            => ReadVersionTwo(path, true, out game, out _);

        internal static void WriteVersionTwo(string path, ReplayRecordedGame game)
        {
            path = ReplayPath(path);
            ArgumentNullException.ThrowIfNull(game);
            if (!ValidTarget(game.Target))
                throw new InvalidDataException("Replay song identity is invalid.");
            var id = ReplayUtf8.GetBytes(game.Target.SongId);
            var entries = game.Events.Span;
            int parameterLength = game.GameplayParameters.Length;
            if (!game.Result.IsValid() || !TrySizeVersionTwo(id.Length, parameterLength, entries.Length, out int size) ||
                !ValidateVersionTwoEntries(entries))
                throw new InvalidDataException("Replay timeline or size is invalid.");

            var file = new byte[size];
            var head = file.AsSpan(0, VersionTwoHeaderSize);
            Magic.CopyTo(head);
            BinaryPrimitives.WriteUInt16LittleEndian(head[8..], VersionTwo);
            head[10] = (byte)game.Target.Source;
            head[11] = game.Target.DifficultySlot;
            BinaryPrimitives.WriteUInt16LittleEndian(head[12..], (ushort)id.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(head[14..], (ushort)parameterLength);
            BinaryPrimitives.WriteInt32LittleEndian(head[16..], entries.Length);
            BinaryPrimitives.WriteInt32LittleEndian(head[20..], ReplayResultSummary.Width);
            DecodeSha256(game.Target.Version.ChartSha256).CopyTo(head[24..]);
            DecodeSha256(game.Target.Version.JudgmentSha256).CopyTo(head[56..]);

            var payload = file.AsSpan(VersionTwoHeaderSize);
            id.CopyTo(payload);
            game.GameplayParameters.Span.CopyTo(payload[id.Length..]);
            payload = payload[(id.Length + parameterLength)..];
            foreach (var entry in entries)
            {
                payload[0] = (byte)entry.Kind;
                BinaryPrimitives.WriteDoubleLittleEndian(payload[1..], entry.ChartTimeMs);
                BinaryPrimitives.WriteDoubleLittleEndian(payload[9..], entry.InputTimeSeconds);
                BinaryPrimitives.WriteUInt64LittleEndian(payload[17..], entry.Data);
                payload = payload[VersionTwoEntrySize..];
            }
            game.Result.Write(payload);
            SHA256.HashData(file.AsSpan(0, size - HashSize)).CopyTo(payload[ReplayResultSummary.Width..]);
            Publish(path, file);
        }

        private static ReplayReadStatus ReadVersionTwo(string path, bool decode,
            out ReplayRecordedGame game, out byte[] envelope)
        {
            game = null;
            envelope = null;
            path = ReplayPath(path);
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.Read, 4096, FileOptions.SequentialScan);
            if (stream.Length < VersionOffset + sizeof(ushort) || stream.Length > MaxFileBytes)
                return ReplayReadStatus.Malformed;

            Span<byte> head = stackalloc byte[VersionTwoHeaderSize];
            int prefixLength = VersionOffset + sizeof(ushort);
            if (!Fill(stream, head[..prefixLength]) || !head[..Magic.Length].SequenceEqual(Magic))
                return ReplayReadStatus.Malformed;
            if (BinaryPrimitives.ReadUInt16LittleEndian(head[8..]) != VersionTwo)
                return ReplayReadStatus.UnsupportedVersion;
            if (!Fill(stream, head[prefixLength..]))
                return ReplayReadStatus.Malformed;

            int idLength = BinaryPrimitives.ReadUInt16LittleEndian(head[12..]);
            int parameterLength = BinaryPrimitives.ReadUInt16LittleEndian(head[14..]);
            int count = BinaryPrimitives.ReadInt32LittleEndian(head[16..]);
            if (BinaryPrimitives.ReadInt32LittleEndian(head[20..]) != ReplayResultSummary.Width ||
                !TrySizeVersionTwo(idLength, parameterLength, count, out int size) || stream.Length != size)
                return ReplayReadStatus.Malformed;

            var file = new byte[size];
            head.CopyTo(file);
            if (!Fill(stream, file.AsSpan(VersionTwoHeaderSize)) || stream.ReadByte() != -1 ||
                !file.AsSpan(size - HashSize).SequenceEqual(SHA256.HashData(file.AsSpan(0, size - HashSize))))
                return ReplayReadStatus.Malformed;

            var payload = file.AsSpan(VersionTwoHeaderSize);
            string id;
            try { id = ReplayUtf8.GetString(payload[..idLength]); }
            catch (DecoderFallbackException) { return ReplayReadStatus.Malformed; }
            var target = new ReplayTarget((ReplaySongSource)head[10], id, head[11],
                new ReplayFileIdentity(Convert.ToHexString(head.Slice(24, HashSize)),
                    Convert.ToHexString(head.Slice(56, HashSize))));
            if (!ValidTarget(target))
                return ReplayReadStatus.Malformed;

            var events = decode ? new ReplayRecordedEvent[count] : null;
            var parameters = payload.Slice(idLength, parameterLength);
            payload = payload[(idLength + parameterLength)..];
            bool evaluated = false;
            ReplayRecordedEvent previous = default;
            for (int i = 0; i < count; i++)
            {
                var entry = new ReplayRecordedEvent((ReplayRecordedEventKind)payload[0],
                    BinaryPrimitives.ReadDoubleLittleEndian(payload[1..]),
                    BinaryPrimitives.ReadDoubleLittleEndian(payload[9..]),
                    BinaryPrimitives.ReadUInt64LittleEndian(payload[17..]));
                if (!ValidVersionTwoEntry(entry, i, count) || !FollowsVersionTwoEvent(previous, entry))
                    return ReplayReadStatus.Malformed;
                previous = entry;
                evaluated |= entry.Kind == ReplayRecordedEventKind.Evaluate;
                if (events != null)
                    events[i] = entry;
                payload = payload[VersionTwoEntrySize..];
            }
            var result = ReplayResultSummary.Read(payload);
            if (!evaluated || !result.IsValid())
                return ReplayReadStatus.Malformed;
            if (decode)
                game = new ReplayRecordedGame(target, parameters.ToArray(), events, result);
            else
                envelope = file;
            return ReplayReadStatus.Success;
        }

        private static bool ValidTarget(in ReplayTarget target)
        {
            if (target.Source > ReplaySongSource.Custom || target.DifficultySlot > 3 ||
                string.IsNullOrWhiteSpace(target.SongId))
                return false;
            foreach (char c in target.SongId)
                if (char.IsControl(c) || c == '/' || c == '\\')
                    return false;
            return true;
        }

        private static bool TrySizeVersionTwo(int idLength, int parameters, int count, out int size)
        {
            size = 0;
            if (idLength < 1 || idLength > ushort.MaxValue || parameters < 0 || parameters > MaxParametersBytes ||
                count < 3 || count > MaxEntries || (long)count * Unsafe.SizeOf<ReplayRecordedEvent>() > MaxDecodedBytes)
                return false;
            long total = VersionTwoHeaderSize + idLength + parameters +
                (long)count * VersionTwoEntrySize + ReplayResultSummary.Width + HashSize;
            if (total > MaxFileBytes)
                return false;
            size = (int)total;
            return true;
        }

        private static bool ValidateVersionTwoEntries(ReadOnlySpan<ReplayRecordedEvent> entries)
        {
            bool evaluated = false;
            ReplayRecordedEvent previous = default;
            for (int i = 0; i < entries.Length; i++)
            {
                if (!ValidVersionTwoEntry(entries[i], i, entries.Length) || !FollowsVersionTwoEvent(previous, entries[i]))
                    return false;
                previous = entries[i];
                evaluated |= entries[i].Kind == ReplayRecordedEventKind.Evaluate;
            }
            return evaluated;
        }

        private static bool ValidVersionTwoEntry(in ReplayRecordedEvent entry, int index, int total)
            => entry.IsValid() && (index != 0 || entry.Kind == ReplayRecordedEventKind.Anchor) &&
                (entry.Kind == ReplayRecordedEventKind.Complete) == (index == total - 1);

        private static bool FollowsVersionTwoEvent(in ReplayRecordedEvent previous, in ReplayRecordedEvent next)
            => previous.Kind != ReplayRecordedEventKind.SkynoteAction ||
                (next.Kind == ReplayRecordedEventKind.Evaluate && previous.ChartTimeMs == next.ChartTimeMs &&
                    previous.InputTimeSeconds == next.InputTimeSeconds);
    }
}
