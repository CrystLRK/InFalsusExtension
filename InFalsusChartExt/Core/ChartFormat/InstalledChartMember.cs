using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
#if MELONLOADER
using IfceRef0004;
#elif BEPINEX
using IfceRef0005;
#endif

namespace InFalsusChartExt
{
    internal static class InstalledChartMember
    {
        private static readonly Lazy<IntPtr> Reader = new(ResolveReader);

        private static IntPtr ResolveReader()
        {
            try
            {
                return NativeChartMethods.Reader(
                    Il2CppClassPointerStore<IfceRef0018>.NativeClassPtr,
                    Il2CppClassPointerStore<IfceRef0014>.NativeClassPtr,
                    Il2CppClassPointerStore<Il2CppSystem.Span<byte>>.NativeClassPtr);
            }
            catch (Exception error)
            {
                ChartExtMod.Log.Warning("[ChartExt] Official chart reader unavailable: " + error.Message);
                return IntPtr.Zero;
            }
        }

        private const int MaximumChartBytes = Icp1Codec.HeaderSize +
            1_000_000 * Icp1Codec.NoteSize + 100_000 * OwnedNativeValueCodec.EventSize;

        internal static unsafe bool TryRead(string key, out byte[] bytes)
        {
            bytes = null;
            var container = IfceRef0014.IfceRef0015;
            if (container == null || !container.IfceRef0016(key, out int index) || index < 0)
                return false;
            int length = container.IfceRef0017(index);
            if (length < Icp1Codec.HeaderSize || length > MaximumChartBytes)
                return false;

            IntPtr read = Reader.Value;
            if (read == IntPtr.Zero)
                return false;

            // The same member flags as _s._VA preserve the native archive transform.
            var member = container.IfceRef0019(index, (IfceRef0014.IfceRef0020)5);
            if (member == null)
                return false;
            try
            {
                var payload = new byte[length];
                fixed (byte* destination = payload)
                {
                    uint offset = 0;
                    uint count = 0;
                    var span = new NativeByteSpan { Data = destination, Length = length };
                    void** args = stackalloc void*[3] { &offset, &span, &count };
                    IntPtr exception = IntPtr.Zero;
                    IL2CPP.il2cpp_runtime_invoke(read, member.Pointer, args, ref exception);
                    Il2CppException.RaiseExceptionIfNecessary(exception);
                    if (count != (uint)length)
                        return false;
                }
                bytes = payload;
                return true;
            }
            finally
            {
                member.Dispose();
            }
        }

        [StructLayout(LayoutKind.Explicit, Size = 16)]
        private unsafe struct NativeByteSpan
        {
            [FieldOffset(0)] internal byte* Data;
            [FieldOffset(8)] internal int Length;
        }
    }
}
