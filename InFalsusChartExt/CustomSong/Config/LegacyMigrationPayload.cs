using System;
using System.IO;

namespace InFalsusChartExt.CustomSong.Config
{
    // Exact managed validation stages from CustomChartPayloadSource; never pins IL2CPP arrays.
    internal static class LegacyMigrationPayload
    {
        private const ulong SamXorKey = 0xA5C39E7D4B2816F0UL;
        internal static void Validate(string path, string parserKey)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (string.Equals(Path.GetExtension(path), ".sam", StringComparison.OrdinalIgnoreCase))
                DecodeSam(bytes);
            TrimToStructuralLength(ref bytes);
            if (!Icp1Codec.TryDecode(bytes, parserKey, out Icp1Codec.Chart chart) || !IsPlausible(chart))
                throw new InvalidDataException("legacy chart failed payload validation: " + path);
        }

        private static void DecodeSam(byte[] bytes)
        {
            for (int i = 0; i < bytes.Length; i++)
            {
                bytes[i] ^= (byte)(
                    SamXorKey >> (8 * (i & 7)));
            }
        }

        private static void TrimToStructuralLength(ref byte[] bytes)
        {
            if (bytes.Length < 28 ||
                bytes[0] != (byte)'I' ||
                bytes[1] != (byte)'C' ||
                bytes[2] != (byte)'P' ||
                bytes[3] != (byte)'1')
            {
                throw new InvalidDataException(
                    "chart payload is not ICP1");
            }

            uint noteCount = ReadUInt32(bytes, 12);
            uint eventCount = ReadUInt32(bytes, 16);
            long length = 28L +
                          80L * noteCount +
                          32L * eventCount;
            if (length < 28 ||
                length > bytes.Length ||
                length > int.MaxValue)
            {
                throw new InvalidDataException(
                    $"invalid ICP1 structural length {length}");
            }
            if (length != bytes.Length)
                Array.Resize(ref bytes, (int)length);
        }

        private static bool IsPlausible(Icp1Codec.Chart chart)
        {
            if (chart is null) return false;
            for (int i = 0; i < chart.Notes.Count; i++)
            {
                Icp1Codec.Note note = chart.Notes[i];
                if (note is null ||
                    note.Type < 1 ||
                    note.Type > 5 ||
                    note.Side > 4)
                {
                    return false;
                }
            }
            for (int i = 0; i < chart.Events.Count; i++)
            {
                Icp1Codec.Event item = chart.Events[i];
                if (item is null || item.Type > 5)
                    return false;
            }
            return true;
        }

        private static uint ReadUInt32(byte[] bytes, int offset) =>
            (uint)(bytes[offset] |
                   (bytes[offset + 1] << 8) |
                   (bytes[offset + 2] << 16) |
                   (bytes[offset + 3] << 24));
    }
}
