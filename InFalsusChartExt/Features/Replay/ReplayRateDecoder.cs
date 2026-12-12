using System;
using System.Buffers.Binary;
using System.Threading;
using InFalsusChartExt.CustomSong.Audio;
using static InFalsusChartExt.ReplayRateFmod;

namespace InFalsusChartExt
{
    internal sealed class ReplayRateDecoder : IDisposable
    {
        private const int CacheFrames = 32768;
        private const int EndOfFile = 16;
        private IntPtr _sound;
        private byte[] _pcm;
        private int _bytesPerSample, _format, _cachedFrames;
        private long _cacheStart = -1;
        private readonly PracticeRateMetrics _metrics;
        private readonly long _sourceFrames;
        private readonly bool _sequential;
        private bool Paged => _sequential || _metrics != null;
        private int _page, _previousFrames;
        private long _previousStart = -1;
        private double _sourcePerMixFrame;

        internal int Channels { get; private set; }
        internal long Frames { get; private set; }

        internal ReplayRateDecoder(IntPtr system, string path, ulong fileContext, int mixRate, PracticeRateMetrics metrics = null, bool sequential = false, long? endFrame = null)
        {
            try
            {
                var info = new SoundInfo
                {
                    Size = 224,
                    FileContext = (IntPtr)unchecked((long)fileContext),
                    IgnoreSystemFilesystem = fileContext == 0 ? 1 : 0,
                };
                uint mode = 0x6089u | (fileContext == 0 ? 0u : 0x0A000000u);
                Require(OpenDecode(system, path ?? "", mode, ref info, out _sound), "open replay source");
                Require(GetFormat(_sound, out _, out _format, out int channels, out int bits), "read replay PCM format");
                Require(GetDefaults(_sound, out float sampleRate, out _), "read replay source rate");
                Require(FmodExports.GetLength(_sound, out uint srcFrames, Pcm), "read replay source length");
                if (channels is < 1 or > 8 || !float.IsFinite(sampleRate) || sampleRate is < 8000f or > 384000f ||
                    srcFrames == 0 || (_format, bits) is not ((2, 16) or (3, 24) or (4, 32) or (5, 32)))
                    throw new InvalidOperationException("Unsupported replay source PCM format.");
                Channels = channels;
                _bytesPerSample = bits / 8;
                _sourcePerMixFrame = sampleRate / (double)mixRate;
                Frames = (long)Math.Ceiling(srcFrames / _sourcePerMixFrame);
                _metrics = metrics;
                _sequential = sequential;
                if (endFrame.HasValue) Frames = Math.Clamp(endFrame.Value, 0, Frames);
                _sourceFrames = Math.Min(srcFrames, (long)Math.Ceiling(Frames * _sourcePerMixFrame));
                _pcm = new byte[CacheFrames * Channels * _bytesPerSample * (Paged ? 2 : 1)];
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal unsafe void Fill(long start, Span<float> frames, CancellationToken cancel)
        {
            if (Paged)
            {
                FillPractice(start, frames, cancel);
                return;
            }
            for (int i = 0; i < frames.Length / Channels; i++)
            {
                var target = frames.Slice(i * Channels, Channels);
                long frame = start + i;
                if (frame < 0 || frame >= Frames)
                {
                    target.Clear();
                    continue;
                }
                double position = frame * _sourcePerMixFrame;
                long first = (long)position;
                if (_cacheStart < 0 || first < _cacheStart || first + 1 >= _cacheStart + CacheFrames)
                {
                    cancel.ThrowIfCancellationRequested();
                    Require(SeekDecode(_sound, checked((uint)first)), "seek replay PCM");
                    fixed (byte* ptr = _pcm)
                    {
                        int result = ReadDecode(_sound, (IntPtr)ptr, (uint)_pcm.Length, out uint bytes);
                        if (result != EndOfFile && result != EndOfFile + 1) Require(result, "decode replay PCM");
                        _cachedFrames = (int)bytes / (Channels * _bytesPerSample);
                    }
                    _cacheStart = first;
                }
                int index = (int)(first - _cacheStart);
                float ratio = (float)(position - first);
                for (int channel = 0; channel < Channels; channel++)
                {
                    float a = Read(index, channel);
                    float b = index + 1 < _cachedFrames ? Read(index + 1, channel) : a;
                    target[channel] = a + (b - a) * ratio;
                }
            }
        }

        // Stretch grains overlap. Keep the tail of the preceding decode page across a refill.
        private void FillPractice(long start, Span<float> frames, CancellationToken cancel)
        {
            for (int i = 0; i < frames.Length / Channels; i++)
            {
                long frame = start + i;
                var target = frames.Slice(i * Channels, Channels);
                if (frame < 0 || frame >= Frames)
                {
                    target.Clear();
                    continue;
                }
                double position = frame * _sourcePerMixFrame;
                long first = (long)position;
                int left = ResolveSample(first, cancel);
                int right = first + 1 < _sourceFrames ? ResolveSample(first + 1, cancel) : left;
                float ratio = (float)(position - first);
                for (int ch = 0; ch < Channels; ch++)
                {
                    float a = Read(left, ch);
                    target[ch] = a + (Read(right, ch) - a) * ratio;
                }
            }
        }

        private unsafe int ResolveSample(long sample, CancellationToken cancel)
        {
            if (_cacheStart >= 0 && (ulong)(sample - _cacheStart) < (ulong)_cachedFrames)
                return _page * CacheFrames + (int)(sample - _cacheStart);
            if (_previousStart >= 0 && (ulong)(sample - _previousStart) < (ulong)_previousFrames)
                return (1 - _page) * CacheFrames + (int)(sample - _previousStart);

            cancel.ThrowIfCancellationRequested();
            if (sample < 0 || sample >= _sourceFrames)
                throw new InvalidOperationException("Practice PCM request is outside the source.");
            long next = _cacheStart + _cachedFrames;
            bool contiguous = _sequential && _cacheStart >= 0 && sample >= next && sample - next < CacheFrames;
            long first = contiguous ? next : sample;
            _previousStart = first == next ? _cacheStart : -1;
            _previousFrames = _cachedFrames;
            _page = 1 - _page;
            int stride = Channels * _bytesPerSample;
            int pageBytes = CacheFrames * stride;
            if (!contiguous)
            {
                long seek = PracticeRateMetrics.Timestamp();
                Require(SeekDecode(_sound, checked((uint)first)), "seek PCM page");
                _metrics?.Seek.Add(seek);
            }
            long tick = PracticeRateMetrics.Timestamp();
            int count = 0;
            int requested = _sequential ? (int)Math.Min(CacheFrames, _sourceFrames - first) : CacheFrames;
            fixed (byte* ptr = _pcm)
            {
                do
                {
                    cancel.ThrowIfCancellationRequested();
                    uint wanted = (uint)((requested - count) * stride);
                    int result = ReadDecode(_sound, (IntPtr)(ptr + _page * pageBytes + count * stride), wanted, out uint bytes);
                    if (result != EndOfFile && result != EndOfFile + 1) Require(result, "decode PCM page");
                    if (bytes == 0 || bytes > wanted || bytes % stride != 0)
                        throw new InvalidOperationException("Invalid PCM page length.");
                    count += (int)bytes / stride;
                } while (_sequential && first + count <= sample);
            }
            _metrics?.Read.Add(tick);
            _cacheStart = first;
            _cachedFrames = count;
            return _page * CacheFrames + (int)(sample - first);
        }

        private float Read(int index, int channel)
        {
            if (!Paged && index >= _cachedFrames) return 0;
            var bytes = _pcm.AsSpan((index * Channels + channel) * _bytesPerSample, _bytesPerSample);
            float value = _format switch
            {
                2 => BinaryPrimitives.ReadInt16LittleEndian(bytes) / 32768f,
                3 => (bytes[0] | bytes[1] << 8 | (sbyte)bytes[2] << 16) / 8388608f,
                4 => BinaryPrimitives.ReadInt32LittleEndian(bytes) / 2147483648f,
                5 => BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(bytes)),
                _ => 0f,
            };
            return float.IsFinite(value) ? value : 0f;
        }

        public void Dispose()
        {
            if (_sound == IntPtr.Zero) return;
            FmodExports.Release(_sound);
            _sound = IntPtr.Zero;
        }
    }
}
