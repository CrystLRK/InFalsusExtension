using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InFalsusChartExt.CustomSong.Audio;
using static InFalsusChartExt.ReplayRateFmod;

namespace InFalsusChartExt
{
    internal sealed class ReplayRateAudio : IDisposable
    {
        private const int BlockFrames = 8192;
        private const int InFlight = 3;
        private static int _preparing;

        internal readonly record struct Output(IntPtr System, IntPtr Parent, int Rate, uint Buffer, float Gain, int Priority);
        private readonly record struct Block(short[] Pcm, int Frames, int Channels, int Offset = 0);
        private readonly record struct Voice(IntPtr Sound, IntPtr Channel, ulong Start, ulong End);
        // A visit owns one immutable result. Only the game thread publishes it,
        // after the worker has relinquished the decoder and its source lease.
        internal sealed class Cache
        {
            internal readonly record struct Key(string Path, ulong Context, double Offset, decimal Rate, int SampleRate,
                double Start, double End, long Stamp);
            internal sealed class Clip
            {
                internal readonly Key Identity;
                internal readonly short[][] Pages;
                internal readonly long Frames;
                internal readonly int Channels;
                internal Clip(Key key, short[][] pages, long frames, int channels)
                {
                    Identity = key;
                    Pages = pages;
                    Frames = frames;
                    Channels = channels;
                }
            }
            internal Clip Current;
        }

        private readonly Cache _cache;
        private readonly Cache.Key _key;
        private Cache.Clip _clip;
        private int _progress;
        private long _rendered;
        private readonly long _created = PracticeRateMetrics.Timestamp();
        internal int Progress => _cache == null ? -1 : Volatile.Read(ref _progress);
        internal bool Preparing => _cache != null && !_finished;
        private bool _published;
        private readonly Output _output;
        private readonly double _rate, _target;
        internal PracticeRateMetrics Metrics { get; }
        private readonly ulong _silence;
        private readonly ulong? _rangeFrames;
        private readonly ConcurrentQueue<Block> _ready = new();
        private readonly ConcurrentQueue<short[]> _free = new();
        private readonly Queue<Voice> _voices = new(InFlight);
        private readonly CancellationTokenSource _cancel = new();
        private readonly SemaphoreSlim _needsBlock = new(InFlight);
        private readonly Task _producer;
        private IntPtr _group;
        private ulong _origin, _next, _leadInFrames;
        private int _readyCount;
        private volatile bool _finished;
        private Exception _error;
        private bool _disposed, _faulted;

        internal bool Underrun { get; private set; }

        internal ReplayRateAudio(Output output, string path, ulong fileContext, IDisposable lease,
            double target, double offset, double rate, double? endMs = null, PracticeRateMetrics metrics = null, Cache cache = null, decimal? exactRate = null)
        {
            Metrics = metrics;
            _output = output;
            _target = target;
            _rate = rate;
            try
            {
                if (!double.IsFinite(rate) || rate < .2d || !double.IsFinite(target) || !double.IsFinite(offset))
                    throw new ArgumentOutOfRangeException(nameof(rate));
                _silence = (ulong)Math.Round(Math.Max(0d, offset - target) * output.Rate / (1000d * rate));
                _rangeFrames = endMs is double end
                    ? checked((ulong)Math.Ceiling(Math.Max(0d, end - target) * output.Rate / (1000d * rate))) : null;
                if (rate > 1d)
                {
                    if (endMs is not double boundary || !double.IsFinite(boundary) || boundary <= target ||
                        (boundary - target) * output.Rate / (1000d * rate) < 1d)
                        throw new InvalidOperationException("选段变速后不足一个输出采样帧。");
                    _cache = cache ?? new Cache();
                    _key = new Cache.Key(path, fileContext, offset, exactRate ?? (decimal)rate, output.Rate,
                        target, boundary, fileContext == 0 && !string.IsNullOrEmpty(path)
                            ? System.IO.File.GetLastWriteTimeUtc(path).Ticks : 0);
                }
                Require(CreateGroup(output.System, "IFCE Replay Speed", out _group), "create replay group");
                Require(AddGroup(output.Parent, _group, 1, IntPtr.Zero), "connect replay group");
                if (_cache != null)
                {
                    var hit = _cache.Current;
                    if (hit != null && hit.Identity.Start <= target && hit.Identity.End >= _key.End &&
                        (hit.Identity with { Start = target, End = _key.End }) == _key)
                    {
                        _clip = hit;
                        _finished = true;
                        _progress = 100;
                        lease?.Dispose();
                        return;
                    }
                    _cache.Current = null;
                }
                var token = _cancel.Token;
                _producer = Task.Run(() => Produce(path, fileContext, lease, Math.Max(0d, target - offset), token));
            }
            catch
            {
                lease?.Dispose();
                Dispose();
                throw;
            }
        }

        private void Produce(string path, ulong context, IDisposable lease, double sourceMs, CancellationToken cancel)
        {
            bool claimed = false;
            try
            {
                while (Interlocked.CompareExchange(ref _preparing, 1, 0) != 0)
                {
                    if (cancel.WaitHandle.WaitOne(10)) return;
                }
                claimed = true;
                cancel.ThrowIfCancellationRequested();
                long? endFrame = _cache == null ? null :
                    checked((long)Math.Ceiling(Math.Max(0d, _key.End - _key.Offset) * _output.Rate / 1000d));
                using var decoder = new ReplayRateDecoder(_output.System, path, context, _output.Rate, Metrics,
                    _cache != null, endFrame);
                var stretch = new ReplayRateStretch(decoder, _output.Rate, (long)Math.Round(sourceMs * _output.Rate / 1000d), _rate);
                long remaining = _rangeFrames is ulong limit
                    ? (long)Math.Min((ulong)stretch.Remaining, limit > _silence ? limit - _silence : 0)
                    : stretch.Remaining;
                if (_cache != null)
                {
                    long bytes = checked(remaining * decoder.Channels * sizeof(short));
                    if (bytes > GC.GetGCMemoryInfo().TotalAvailableMemoryBytes - GC.GetTotalMemory(false))
                        throw new InvalidOperationException("可用内存不足，请缩短预设范围。");
                    var pages = new short[checked((int)((remaining + BlockFrames - 1) / BlockFrames))][];
                    long total = remaining;
                    for (int i = 0; i < pages.Length; i++)
                    {
                        cancel.ThrowIfCancellationRequested();
                        int length = (int)Math.Min(BlockFrames, remaining);
                        var page = new short[length * decoder.Channels];
                        long tick = PracticeRateMetrics.Timestamp();
                        stretch.Read(page, cancel);
                        Metrics?.Stretch.Add(tick);
                        pages[i] = page;
                        remaining -= length;
                        Interlocked.Exchange(ref _rendered, total - remaining);
                        Volatile.Write(ref _progress, (int)((i + 1L) * 99 / pages.Length));
                    }
                    cancel.ThrowIfCancellationRequested();
                    _clip = new Cache.Clip(_key, pages, total, decoder.Channels);
                    return;
                }
                while (remaining > 0)
                {
                    _needsBlock.Wait(cancel);
                    if (!_free.TryDequeue(out var samples)) samples = new short[BlockFrames * decoder.Channels];
                    int frames = (int)Math.Min(BlockFrames, remaining);
                    long start = Metrics != null ? PracticeRateMetrics.Timestamp() : 0;
                    stretch.Read(samples.AsSpan(0, frames * decoder.Channels), cancel);
                    Metrics?.Stretch.Add(start);
                    remaining -= frames;
                    _ready.Enqueue(new Block(samples, frames, decoder.Channels));
                    Interlocked.Increment(ref _readyCount);
                }
            }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
            catch (Exception error) { Volatile.Write(ref _error, error); }
            finally
            {
                try { lease?.Dispose(); }
                catch (Exception release) { Volatile.Write(ref _error, release); }
                finally
                {
                    if (claimed) Interlocked.Exchange(ref _preparing, 0);
                    _finished = true;
                }
            }
        }

        internal bool Prepared
        {
            get
            {
                ThrowIfFailed();
                if (_cache == null) return _finished || Volatile.Read(ref _readyCount) >= InFlight;
                if (!_finished) return false;
                ThrowIfFailed();
                if (!_published) PublishClip();
                return true;
            }
        }

        private void PublishClip()
        {
            var clip = _clip ?? throw new InvalidOperationException("没有可播放的变速音频。");
            double first = Math.Max(clip.Identity.Start, _key.Offset);
            long cursor = Math.Clamp((long)Math.Round((Math.Max(_target, _key.Offset) - first) *
                _output.Rate / (1000d * _rate)), 0L, clip.Frames);
            long left = Math.Min(clip.Frames - cursor,
                _rangeFrames.Value > _silence ? checked((long)(_rangeFrames.Value - _silence)) : 0L);
            while (left > 0)
            {
                var page = clip.Pages[(int)(cursor / BlockFrames)];
                int offset = (int)(cursor % BlockFrames);
                int count = (int)Math.Min(left, page.Length / clip.Channels - offset);
                _ready.Enqueue(new Block(page, count, clip.Channels, offset));
                _readyCount++;
                cursor += count;
                left -= count;
            }
            _cache.Current = clip;
            _published = true;
            _progress = 100;
            Metrics?.Report($"prepared cache={_producer == null} bytes={clip.Frames * clip.Channels * 2} elapsedMs={(PracticeRateMetrics.Timestamp() - _created) * 1000d / System.Diagnostics.Stopwatch.Frequency:F1}");
        }

        internal long Rendered => Interlocked.Read(ref _rendered);

        private ulong Clock()
        {
            long start = Metrics != null ? PracticeRateMetrics.Timestamp() : 0;
            Require(FmodExports.GetGroupClock(_group, out ulong clock), "read replay group clock");
            Metrics?.Clock.Add(start);
            return clock;
        }

        internal void Schedule(double leadInMs = 0d)
        {
            ThrowIfFailed();
            if (_origin != 0 || !Prepared) throw new InvalidOperationException("Replay audio is not ready to schedule.");
            _leadInFrames = checked((ulong)Math.Round(leadInMs * _output.Rate / 1000d));
            _origin = checked(Clock() + Math.Max(6ul * _output.Buffer, (ulong)_output.Rate / 10) + _leadInFrames);
            _next = checked(_origin + _silence);
            Pump(Clock());
        }

        internal bool TryGetTime(out double ms) => TryGetTime(out ms, advanceAudio: true);

        internal bool TryGetTime(out double ms, bool advanceAudio) =>
            TryGetTime(out ms, out _, advanceAudio, includeLeadIn: false);

        internal bool TryGetPracticeTime(out double ms, out double remainingLeadMs, bool advanceAudio) =>
            TryGetTime(out ms, out remainingLeadMs, advanceAudio, includeLeadIn: true);

        private bool TryGetTime(out double ms, out double remainingLeadMs, bool advanceAudio, bool includeLeadIn)
        {
            ms = _target;
            remainingLeadMs = 0d;
            if (_disposed || _origin == 0) return false;
            ulong now = Clock();
            if (now < _origin)
            {
                if (!includeLeadIn || now < _origin - _leadInFrames)
                    return false;
                remainingLeadMs = (_origin - now) * 1000d / _output.Rate;
                ms -= remainingLeadMs * _rate;
                return true;
            }
            if (_rangeFrames is ulong limit && now - _origin >= limit)
            {
                ms += (now - _origin) * (1000d * _rate / _output.Rate);
                return true;
            }
            if (advanceAudio)
            {
                long start = 0;
                if (Metrics != null)
                {
                    Metrics.Buffer(((double)_next - now) * 1000d / _output.Rate, Volatile.Read(ref _readyCount));
                    start = PracticeRateMetrics.Timestamp();
                }
                Pump(now);
                Metrics?.Pump.Add(start);
            }
            ulong horizon = Underrun ? Math.Min(now, _next) : now;
            ms += (horizon - _origin) * (1000d * _rate / _output.Rate);
            return true;
        }

        private void Pump(ulong now)
        {
            while (_voices.TryPeek(out var voice) && now >= voice.End && now - voice.End >= _output.Buffer)
                FmodExports.Release(_voices.Dequeue().Sound);

            // Keep the last scheduled frame as a hard horizon if production misses the next slot.
            if (Underrun) return;
            if (_output.Gain > 0f && _voices.TryPeek(out var active) && now >= active.Start && now < active.End &&
                now - active.Start >= _output.Buffer &&
                IsVirtual(active.Channel, out int isVirtual) == 0 && isVirtual != 0)
            {
                Underrun = true;
                return;
            }
            if (now >= _next && (!_finished || Volatile.Read(ref _readyCount) != 0))
            {
                Underrun = true;
                return;
            }
            while (_voices.Count < InFlight && Volatile.Read(ref _readyCount) != 0 && _ready.TryDequeue(out var pcm))
            {
                Interlocked.Decrement(ref _readyCount);
                if (checked(now + _output.Buffer) >= _next && now >= _origin)
                {
                    Underrun = true;
                    return;
                }
                long start = Metrics != null ? PracticeRateMetrics.Timestamp() : 0;
                Arm(pcm);
                Metrics?.Arm.Add(start);
                if (_cache == null)
                {
                    _free.Enqueue(pcm.Pcm);
                    _needsBlock.Release();
                }
            }
            if (_finished && _error != null) Underrun = true;
        }

        private unsafe void Arm(Block pcm)
        {
            var info = new SoundInfo
            {
                Size = 224,
                Length = (uint)(pcm.Frames * pcm.Channels * sizeof(short)),
                Channels = pcm.Channels,
                Frequency = _output.Rate,
                Format = 2,
            };
            IntPtr sound = IntPtr.Zero, channel = IntPtr.Zero;
            try
            {
                fixed (short* data = pcm.Pcm)
                    Require(FmodExports.CreatePcmSound(_output.System, (IntPtr)(data + pcm.Offset * pcm.Channels), 0x1909u, (IntPtr)(&info), out sound),
                        "create replay PCM block");
                Require(FmodExports.Play(_output.System, sound, _group, true, out channel), "open replay PCM block");
                Require(SetVolume(channel, _output.Gain), "apply replay BGM gain");
                Require(SetPriority(channel, _output.Priority), "apply replay BGM priority");
                ulong end = checked(_next + (uint)pcm.Frames);
                Require(SetDelay(channel, _next, end, 1), "schedule replay PCM block");
                Require(FmodExports.SetPaused(channel, false), "arm replay PCM block");
                _voices.Enqueue(new Voice(sound, channel, _next, end));
                _next = end;
            }
            catch
            {
                if (channel != IntPtr.Zero) FmodExports.Stop(channel);
                if (sound != IntPtr.Zero) FmodExports.Release(sound);
                _faulted = true;
                throw;
            }
        }

        private void ThrowIfFailed()
        {
            var error = Volatile.Read(ref _error);
            if (error != null) throw new InvalidOperationException("Cannot prepare replay PCM.", error);
            if (_disposed || _faulted) throw new InvalidOperationException("Replay PCM output is unavailable.");
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _cancel.Cancel();
            if (_group != IntPtr.Zero) StopGroup(_group);
            while (_voices.TryDequeue(out var voice)) FmodExports.Release(voice.Sound);
            if (_group != IntPtr.Zero)
            {
                ReleaseGroup(_group);
                _group = IntPtr.Zero;
            }
            if (_producer == null) DisposeProducerResources(null);
            else _ = _producer.ContinueWith(DisposeProducerResources, CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            Metrics?.Report(Underrun || _faulted || _error != null ? "error" : "stop");
        }

        private void DisposeProducerResources(Task _)
        {
            _cancel.Dispose();
            _needsBlock.Dispose();
            _clip = null;
            _ready.Clear();
            _free.Clear();
        }
    }
}
