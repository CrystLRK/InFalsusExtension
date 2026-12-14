using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace InFalsusChartExt.CustomSong.Audio
{
    internal sealed class RehearsalPcm
    {
        internal readonly byte[] Buffer;
        internal readonly int Length, Channels, SampleRate;

        internal RehearsalPcm(byte[] buffer, int length, int channels, int sampleRate)
        {
            Buffer = buffer;
            Length = length;
            Channels = channels;
            SampleRate = sampleRate;
        }
    }

    internal static unsafe class RehearsalPcmDecoder
    {
        internal const int MaxBytes = 64 * 1024 * 1024;
        private const uint FirstAudio = 0xFFFFFFFD;
        private const uint AllStreams = 0xFFFFFFFE;
        private const uint EndOfStream = 2;
        private const uint StreamTick = 0x100;

        private static readonly Guid MajorType = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        private static readonly Guid Subtype = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static readonly Guid Audio = new("73647561-0000-0010-8000-00aa00389b71");
        private static readonly Guid Pcm = new("00000001-0000-0010-8000-00aa00389b71");

        internal static RehearsalPcm Read(string path, CancellationToken token)
        {
            if (!OperatingSystem.IsWindows()) return null;
            token.ThrowIfCancellationRequested();
            Check(CoInitializeEx(IntPtr.Zero, 0));
            try
            {
                Check(MFStartup(0x20070, 0));
                try { return ReadPcm(path, token); }
                finally { MFShutdown(); }
            }
            finally { CoUninitialize(); }
        }

        private static RehearsalPcm ReadPcm(string path, CancellationToken token)
        {
            IntPtr reader = default, request = default, actual = default, wave = default;
            try
            {
                Check(MFCreateSourceReaderFromURL(path, IntPtr.Zero, &reader));
                var selection = (delegate* unmanaged[Stdcall]<IntPtr, uint, int, int>)Entry(reader, 4);
                Check(selection(reader, AllStreams, 0));
                int selectAudio = selection(reader, FirstAudio, 1);
                if (selectAudio == unchecked((int)0xC00D36B3)) return null;
                Check(selectAudio);
                Check(MFCreateMediaType(&request));
                SetGuid(request, MajorType, Audio);
                SetGuid(request, Subtype, Pcm);
                var setType = (delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, IntPtr, int>)Entry(reader, 7);
                Check(setType(reader, FirstAudio, IntPtr.Zero, request));
                var getType = (delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)Entry(reader, 6);
                Check(getType(reader, FirstAudio, &actual));
                uint waveSize;
                Check(MFCreateWaveFormatExFromMFMediaType(actual, &wave, &waveSize, 0));
                if (wave == IntPtr.Zero || waveSize < sizeof(WaveFormat))
                    throw new InvalidDataException("Missing rehearsal PCM format");
                WaveFormat format = *(WaveFormat*)wave;
                if ((format.Tag is not (1 or 65534)) || format.Bits != 16 ||
                    format.Channels == 0 || format.Rate <= 0 || format.BlockAlign != format.Channels * 2)
                    throw new InvalidDataException("Unsupported rehearsal PCM format");
                return ReadSamples(reader, format, token);
            }
            finally
            {
                if (wave != IntPtr.Zero) CoTaskMemFree(wave);
                Release(actual);
                Release(request);
                Release(reader);
            }
        }

        private static RehearsalPcm ReadSamples(IntPtr reader, WaveFormat format, CancellationToken token)
        {
            using var pcm = new MemoryStream();
            var read = (delegate* unmanaged[Stdcall]<IntPtr, uint, uint, uint*, uint*, long*, IntPtr*, int>)Entry(reader, 9);
            uint flags;
            do
            {
                token.ThrowIfCancellationRequested();
                flags = 0;
                long time = 0;
                IntPtr sample = default;
                try
                {
                    Check(read(reader, FirstAudio, 0, null, &flags, &time, &sample));
                    if ((flags & ~(EndOfStream | StreamTick)) != 0)
                        throw new InvalidDataException("The rehearsal PCM stream changed during decoding");
                    if (sample != IntPtr.Zero) AppendSample(pcm, sample, format, time);
                }
                finally { Release(sample); }
            } while ((flags & EndOfStream) == 0);

            return pcm.Length == 0 ? null :
                new RehearsalPcm(pcm.GetBuffer(), (int)pcm.Length, format.Channels, format.Rate);
        }

        private static void AppendSample(MemoryStream pcm, IntPtr sample, WaveFormat format, long time)
        {
            IntPtr buffer = default;
            try
            {
                var contiguous = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)Entry(sample, 41);
                Check(contiguous(sample, &buffer));
                byte* source;
                uint length;
                var acquire = (delegate* unmanaged[Stdcall]<IntPtr, byte**, uint*, uint*, int>)Entry(buffer, 3);
                Check(acquire(buffer, &source, null, &length));
                try
                {
                    if (length == 0 || length % format.BlockAlign != 0) return;
                    long frame = (long)Math.Round(time * (format.Rate / 10_000_000d));
                    long offset = checked(frame * format.BlockAlign);
                    long end = checked(offset + length);
                    if (end <= 0) return;
                    if (end > MaxBytes) throw new InvalidDataException("Rehearsal PCM exceeds its memory budget");
                    int skip = (int)Math.Max(0, -offset);
                    if (end > pcm.Capacity)
                        pcm.Capacity = (int)Math.Min(MaxBytes, Math.Max(end, Math.Max(65536L, 2L * pcm.Capacity)));
                    pcm.Position = Math.Max(0, offset);
                    pcm.Write(new ReadOnlySpan<byte>(source + skip, (int)length - skip));
                }
                finally
                {
                    var unlock = (delegate* unmanaged[Stdcall]<IntPtr, int>)Entry(buffer, 4);
                    unlock(buffer);
                }
            }
            finally { Release(buffer); }
        }

        private static void SetGuid(IntPtr attributes, Guid key, Guid value)
        {
            var set = (delegate* unmanaged[Stdcall]<IntPtr, Guid*, Guid*, int>)Entry(attributes, 24);
            Check(set(attributes, &key, &value));
        }

        private static IntPtr Entry(IntPtr instance, int slot) => (*(IntPtr**)instance)[slot];

        private static void Release(IntPtr instance)
        {
            if (instance != IntPtr.Zero)
                ((delegate* unmanaged[Stdcall]<IntPtr, uint>)Entry(instance, 2))(instance);
        }

        private static void Check(int result)
        {
            if (result < 0) Marshal.ThrowExceptionForHR(result);
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct WaveFormat
        {
            internal ushort Tag, Channels;
            internal int Rate, BytesPerSecond;
            internal ushort BlockAlign, Bits, ExtraBytes;
        }

        [DllImport("ole32.dll", ExactSpelling = true)]
        private static extern int CoInitializeEx(IntPtr reserved, uint model);
        [DllImport("ole32.dll", ExactSpelling = true)]
        private static extern void CoUninitialize();
        [DllImport("ole32.dll", ExactSpelling = true)]
        private static extern void CoTaskMemFree(IntPtr memory);
        [DllImport("mfplat.dll", ExactSpelling = true)]
        private static extern int MFStartup(uint version, uint flags);
        [DllImport("mfplat.dll", ExactSpelling = true)]
        private static extern int MFShutdown();
        [DllImport("mfplat.dll", ExactSpelling = true)]
        private static extern int MFCreateMediaType(IntPtr* type);
        [DllImport("mfplat.dll", ExactSpelling = true)]
        private static extern int MFCreateWaveFormatExFromMFMediaType(IntPtr mediaType, IntPtr* wave, uint* size, uint flags);
        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int MFCreateSourceReaderFromURL(string url, IntPtr attributes, IntPtr* reader);
    }
}
