using System;
using System.Buffers.Binary;
using System.Collections.Generic;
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
    /// <summary>Reads the installed chart into data used only by the independent visit.</summary>
    internal sealed class PracticeOfficialChartSource : PracticeChartSource
    {
        private const int ChartReadToken = 100663401;
        private const int MaximumChartBytes = OwnedNativeValueCodec.HeaderSize +
            1_000_000 * OwnedNativeValueCodec.NoteSize + 100_000 * OwnedNativeValueCodec.EventSize;

        private static readonly CustomCompilePolicy OfficialPolicy = new(0, false, false);
        private readonly string _key;
        private OwnedNativeValueCodec.NativeValues _values;
        private readonly List<ChartExtState.SpeedEvent> _speeds = new();

        private PracticeOfficialChartSource(string key, PracticeAudioAsset audio, OwnedNativeValueCodec.NativeValues values)
        {
            _key = key;
            Audio = audio;
            _values = values;
            ReadOnlySpan<byte> events = values.Events;
            for (int i = 0; i < values.EventCount; i++)
            {
                var entry = events.Slice(i * 32, 32);
                if (BinaryPrimitives.ReadInt64LittleEndian(entry) != i ||
                    BinaryPrimitives.ReadUInt32LittleEndian(entry[12..]) != 0)
                    continue;
                _speeds.Add(new ChartExtState.SpeedEvent
                {
                    TimeMs = BinaryPrimitives.ReadInt32LittleEndian(entry[8..]),
                    Mult = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(entry[16..])),
                    SourceOrder = i,
                });
            }
        }

        internal override PracticeAudioAsset Audio { get; }

        internal static bool TryRead(string baseName, int slot, out PracticeOfficialChartSource source)
        {
            source = null;
            var container = _BG._RxA;
            if (container == null ||
                !container._DJA(baseName + ".wav", out int audioIndex) ||
                (uint)audioIndex > 0xFFFFFFu ||
                !container._fJA(audioIndex, out int descriptor))
                return false;

            string key = baseName + (char)('0' + slot) + ".spc";
            if (!container._DJA(key, out int chartIndex) || chartIndex < 0 ||
                !TryReadChart(container, chartIndex, out byte[] bytes))
                return false;

            var values = OwnedNativeValueCodec.Build(bytes, key);
            source = new PracticeOfficialChartSource(key, PracticeAudioAsset.OfficialFile(audioIndex, descriptor), values);
            return true;
        }

        private static unsafe bool TryReadChart(_BG container, int index, out byte[] bytes)
        {
            bytes = null;
            int length = container._EJA(index);
            if (length < OwnedNativeValueCodec.HeaderSize || length > MaximumChartBytes)
                return false;

            IntPtr read = IL2CPP.GetIl2CppMethodByToken(Il2CppClassPointerStore<_AG>.NativeClassPtr, ChartReadToken);
            if (read == IntPtr.Zero)
                return false;

            // Same SAM read flags as the game's file-to-chart reader. The handle
            // performs the original transformation before handing back the bytes.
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

        internal override CustomSnapshotRoot Instantiate()
        {
            var values = _values ?? throw new ObjectDisposedException(nameof(PracticeOfficialChartSource));
            var state = new CustomCompileState(OfficialPolicy) { LastChartName = _key };
            state.SpeedEvents.AddRange(_speeds);
            return new CustomSnapshotRoot
            {
                State = state,
                Native = values,
                Ingress = new ChartIngressResult { ChartKey = _key, Source = "PracticeOfficial", VisualChart = new VisualChart() },
            };
        }

        public override void Dispose()
        {
            _values = null;
            _speeds.Clear();
        }
    }
}
