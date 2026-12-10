using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
#if MELONLOADER
using Il2Cpp_k;
#elif BEPINEX
using _k;
#endif

namespace InFalsusChartExt
{
    internal static class InstalledChartMember
    {
        private const int ChartReadToken = 100663401;
        private const int MaximumChartBytes = Icp1Codec.HeaderSize +
            1_000_000 * Icp1Codec.NoteSize + 100_000 * OwnedNativeValueCodec.EventSize;

        internal static unsafe bool TryRead(string key, out byte[] bytes)
        {
            bytes = null;
            var container = _BG._RxA;
            if (container == null || !container._DJA(key, out int index) || index < 0)
                return false;
            int length = container._EJA(index);
            if (length < Icp1Codec.HeaderSize || length > MaximumChartBytes)
                return false;

            IntPtr read = IL2CPP.GetIl2CppMethodByToken(Il2CppClassPointerStore<_AG>.NativeClassPtr, ChartReadToken);
            if (read == IntPtr.Zero)
                return false;

            // The same member flags as _s._VA preserve the native archive transform.
            var member = container._eJA(index, (_BG._CG)5);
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
