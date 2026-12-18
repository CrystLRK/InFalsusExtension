using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Iced.Intel;

namespace InFalsusChartExt.CustomSong.Discovery
{
    /// <summary>Complete verified native availability copy; original bytes stay intact.</summary>
    internal sealed class OwnedDifficultyAvailabilityClone : IDisposable
    {
        private IntPtr _allocation;
        private IntPtr _table;
        internal IntPtr Entry => _allocation;
#if LAYER_CANVAS
        internal static int BodySize => NativeAbiProfileStore.Selected.Int("Availability","bodySize");
#else
        internal const int BodySize = 1132;
#endif
        internal static string BodySha256 => NativeAbiProfileStore.Selected.String("Availability","bodyHash");

        [DllImport("kernel32")] private static extern IntPtr VirtualAlloc(IntPtr address, UIntPtr size, uint allocationType, uint protect);
        [DllImport("kernel32")] private static extern bool VirtualProtect(IntPtr address, UIntPtr size, uint protect, out uint old);
        [DllImport("kernel32")] private static extern bool VirtualFree(IntPtr address, UIntPtr size, uint type);
        [DllImport("kernel32")] private static extern bool FlushInstructionCache(IntPtr process, IntPtr address, UIntPtr size);
        [DllImport("kernel32")] private static extern IntPtr GetCurrentProcess();
        [DllImport("ntdll")] private static extern IntPtr RtlLookupFunctionEntry(ulong pc, out ulong imageBase, IntPtr history);
        [DllImport("ntdll")] private static extern bool RtlAddFunctionTable(IntPtr table, uint count, ulong imageBase);
        [DllImport("ntdll")] private static extern bool RtlDeleteFunctionTable(IntPtr table);

        private static void WriteDisplacement(byte[] bytes, int offset, int size, long value)
        {
            if ((size != 1 && size != 2 && size != 4) ||
                (size == 1 && (value < sbyte.MinValue || value > sbyte.MaxValue)) ||
                (size == 2 && (value < short.MinValue || value > short.MaxValue)) ||
                (size == 4 && (value < int.MinValue || value > int.MaxValue)))
                throw new InvalidOperationException("Availability displacement exceeds its original encoding");
            for (int i = 0; i < size; i++) bytes[offset + i] = (byte)(value >> (i * 8));
        }

        internal static byte[] Relocate(byte[] original, ulong from, ulong to)
        {
            if (original.Length != BodySize || Convert.ToHexString(SHA256.HashData(original)) != BodySha256)
                throw new InvalidOperationException("Custom availability method body does not match the verified game");
            var bytes = (byte[])original.Clone();
            // Only in this complete private copy: skip the character-stage/rating
            // gate after the original identity, flags and chart-presence stages.
#if LAYER_CANVAS
            int gate = NativeAbiProfileStore.Selected.Int("Availability","gateOffset");
            if (gate < 0 || gate >= bytes.Length - 1 || bytes[gate] != 0x76 || bytes[gate+1] != 0x4A)
                throw new InvalidOperationException("Custom availability branch contract failed");
            bytes[gate] = 0xEB;
#else
            if (bytes[0x3E5] != 0x74 || bytes[0x3E6] != 0x4A)
                throw new InvalidOperationException("Custom availability branch contract failed");
            bytes[0x3E5] = 0xEB;
#endif
            var decoder = Decoder.Create(64, new ByteArrayCodeReader(bytes));
            decoder.IP = from;
            // Keep every original prefix and instruction offset. Re-encoding
            // removes the redundant first REX prefix and invalidates unwind.
            while (decoder.IP < from + (uint)bytes.Length)
            {
                decoder.Decode(out var instruction);
                if (instruction.Code == Code.INVALID || instruction.NextIP > from + (uint)bytes.Length)
                    throw new InvalidOperationException("Invalid native availability instruction");
                var offsets = decoder.GetConstantOffsets(instruction);
                int start = checked((int)(instruction.IP - from));
                ulong next = to + (uint)start + (uint)instruction.Length;
                if (instruction.IsIPRelativeMemoryOperand)
                {
                    ulong target = instruction.IPRelativeMemoryAddress;
                    if (target >= from && target < from + (uint)bytes.Length) target = to + target - from;
                    WriteDisplacement(bytes, start + offsets.DisplacementOffset, offsets.DisplacementSize, unchecked((long)(target - next)));
                }
                if (instruction.OpCount > 0 && (instruction.Op0Kind == OpKind.NearBranch64 ||
                    instruction.Op0Kind == OpKind.NearBranch32 || instruction.Op0Kind == OpKind.NearBranch16))
                {
                    ulong target = instruction.NearBranchTarget;
                    if (target >= from && target < from + (uint)bytes.Length) target = to + target - from;
                    WriteDisplacement(bytes, start + offsets.ImmediateOffset, offsets.ImmediateSize, unchecked((long)(target - next)));
                }
            }
            return bytes;
        }

        internal static OwnedDifficultyAvailabilityClone Create(IntPtr original)
        {
            var result = new OwnedDifficultyAvailabilityClone();
            try
            {
                IntPtr function = RtlLookupFunctionEntry((ulong)original.ToInt64(), out ulong image, IntPtr.Zero);
                if (function == IntPtr.Zero || image + (uint)Marshal.ReadInt32(function) != (ulong)original.ToInt64() ||
                    Marshal.ReadInt32(function, 4) - Marshal.ReadInt32(function) != BodySize)
                    throw new InvalidOperationException("Availability unwind boundary is not the verified complete method");
                ulong unwind = image + (uint)Marshal.ReadInt32(function, 8);
                if ((Marshal.ReadByte(new IntPtr((long)unwind)) & 0xF8) != 0)
                    throw new InvalidOperationException("Availability method has unsupported unwind handlers");
                int prologueSize = Marshal.ReadByte(new IntPtr((long)unwind), 1);
                // Below the original image: RIP references remain in signed 32-bit
                // range and the existing unwind info remains addressable by RVA.
                for (long offset = 0x10000; offset <= 0x10000000 && result._allocation == IntPtr.Zero; offset += 0x10000)
                    result._allocation = VirtualAlloc(new IntPtr((long)image - offset), new UIntPtr(0x4000), 0x3000, 0x04);
                if (result._allocation == IntPtr.Zero) throw new InvalidOperationException("No nearby memory for the owned availability method");
                var bytes = new byte[BodySize]; Marshal.Copy(original, bytes, 0, bytes.Length);
                byte[] relocated = Relocate(bytes, (ulong)original.ToInt64(), (ulong)result._allocation.ToInt64());
                if (relocated.Length >= 0x3000) throw new InvalidOperationException("Owned availability method exceeds its allocation");
                var before = Decoder.Create(64, new ByteArrayCodeReader(bytes)); before.IP = (ulong)original.ToInt64();
                var after = Decoder.Create(64, new ByteArrayCodeReader(relocated)); after.IP = (ulong)result._allocation.ToInt64();
                while (before.IP < (ulong)original.ToInt64() + (uint)prologueSize)
                {
                    before.Decode(out var first); after.Decode(out var second);
                    if (first.Code != second.Code || first.Length != second.Length ||
                        first.IP - (ulong)original.ToInt64() != second.IP - (ulong)result._allocation.ToInt64())
                        throw new InvalidOperationException("Availability unwind instruction offsets changed");
                }
                Marshal.Copy(relocated, 0, result._allocation, relocated.Length);
                result._table = result._allocation + 0x3000;
                Marshal.WriteInt32(result._table, 0);
                Marshal.WriteInt32(result._table, 4, relocated.Length);
                Marshal.WriteInt32(result._table, 8, checked((int)(unwind - (ulong)result._allocation.ToInt64())));
                if (!RtlAddFunctionTable(result._table, 1, (ulong)result._allocation.ToInt64()))
                    throw new InvalidOperationException("Owned availability unwind registration failed");
                if (!VirtualProtect(result._allocation, new UIntPtr(0x3000), 0x20, out _) ||
                    !FlushInstructionCache(GetCurrentProcess(), result._allocation, new UIntPtr((uint)relocated.Length)))
                    throw new InvalidOperationException("Owned availability executable protection failed");
                return result;
            }
            catch { result.Dispose(); throw; }
        }

        public void Dispose()
        {
            if (_table != IntPtr.Zero) { RtlDeleteFunctionTable(_table); _table = IntPtr.Zero; }
            if (_allocation != IntPtr.Zero) { VirtualFree(_allocation, UIntPtr.Zero, 0x8000); _allocation = IntPtr.Zero; }
        }
    }
}
