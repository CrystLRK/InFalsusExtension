using System;
using System.Runtime.InteropServices;
using InFalsusChartExt.CustomSong.Audio;
#if MELONLOADER
using IfceRef0002;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using IfceRef0003;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>Owns the timing of one replay's actual gameplay music channel.</summary>
    internal sealed class ReplaySeekAudio
    {
        private const uint TimeUnitMs = 1;
        private const int InvalidChannel = 30;
        internal enum PauseResult { Pending, Paused, SourceEnded, Lost }

        internal sealed class ChannelLostException : InvalidOperationException
        {
            internal ChannelLostException(string message) : base(message) { }
        }

        private readonly IfceRef0338 _worker;
        private readonly IntPtr _controller, _channel, _sound, _group;
        private readonly int _sampleRate;
        private readonly uint _buffer;
        private readonly double _lengthMs, _offsetMs;
        private ulong _startDsp, _silenceFrames, _leadInFrames;
        private double _targetMs, _sourceMs;
        private bool _atEnd, _scheduled;
        private bool _waitingForNativeStart;
        private ulong? _nativeResumeStart;
        private readonly ReplayRateAudio.Output _rateOutput;

        private ReplaySeekAudio(IfceRef0338 worker, IntPtr controller, IntPtr sound, IntPtr channel,
            IntPtr group, int sampleRate, uint buffer, uint length, double offsetMs,
            ReplayRateAudio.Output rateOutput, bool waitingForNativeStart)
        {
            _worker = worker;
            _controller = controller;
            _channel = channel;
            _sound = sound;
            _group = group;
            _sampleRate = sampleRate;
            _buffer = buffer;
            _lengthMs = length;
            _offsetMs = offsetMs;
            _rateOutput = rateOutput;
            _waitingForNativeStart = waitingForNativeStart;
        }

        internal static ReplaySeekAudio TryCapture(bool custom)
        {
            var worker = GameScene.IfceRef0288();
            if (worker == null || !worker.IfceRef0289())
                return null;
            var controller = worker.IfceRef0339?.IfceRef0340;
            if (controller == null || controller.Pointer == IntPtr.Zero)
                return null;
            IntPtr owner = controller.Pointer;
            IntPtr sound = Marshal.ReadIntPtr(owner, NativeLayoutCatalog.CustomSong.AudioSound);
            IntPtr channel = Marshal.ReadIntPtr(owner, NativeLayoutCatalog.CustomSong.AudioChannel);
            if (sound == IntPtr.Zero || channel == IntPtr.Zero ||
                (custom && !CustomSongAudioController.OwnsGameplaySound(sound, channel)))
                return null;
            if (FmodExports.GetChannelGroup(channel, out IntPtr group) != 0 || group == IntPtr.Zero ||
                FmodExports.GetSystem(sound, out IntPtr system) != 0 || system == IntPtr.Zero ||
                FmodExports.GetSampleRate(system, out int rate) != 0 || rate <= 0 ||
                FmodExports.GetDspBufferSize(system, out uint buffer) != 0 || buffer == 0 ||
                FmodExports.GetLength(sound, out uint length, TimeUnitMs) != 0 || length == 0)
                return null;
            ReplayRateAudio.Output output = default;
            try
            {
                if (OperatingSystem.IsWindows() && ReplayRateFmod.GetVolume(channel, out float gain) == 0 &&
                    float.IsFinite(gain) && ReplayRateFmod.GetPriority(channel, out int priority) == 0)
                    output = new ReplayRateAudio.Output(system, group, rate, buffer, gain, priority);
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            return new ReplaySeekAudio(worker, owner, sound, channel, group, rate, buffer, length,
                custom && ChartExtState.HasAudioOffset ? ChartExtState.AudioOffsetMs : 0, output,
                (int)GameScene.IfceRef0275() == 3);
        }

        internal double OffsetMs => _offsetMs;

        internal bool NativeWorkerPaused => IsCurrent && _worker.IfceRef0339 is { } audio && !audio.IfceRef0341 &&
            FmodExports.GetPaused(_channel, out int paused) == 0 && paused != 0;

        internal bool TryFinishNativeResume()
        {
            RequireCurrent();
            if (_worker.IfceRef0339 is not { } audio || !audio.IfceRef0341 || audio.IfceRef0342 < 0)
                return false;

            if (!_nativeResumeStart.HasValue)
            {
                Require(FmodExports.GetDelay(_channel, out ulong start), "read native practice schedule");
                if (_offsetMs != 0d)
                {
                    // The worker seeks again before publishing _IwA and its DSP start.
                    // Apply the chart's audio offset to that published schedule.
                    if (checked(ReadClock() + _buffer) >= start)
                        throw new InvalidOperationException("The native practice resume missed its audio scheduling window.");
                    uint sourcePosition = (uint)Math.Round(Math.Clamp(_targetMs - _offsetMs, 0d, _lengthMs - 1d));
                    Require(FmodExports.SetPosition(_channel, sourcePosition, TimeUnitMs), "restore practice audio offset");
                    ulong silence = checked((ulong)Math.Round(Math.Max(0d, _offsetMs - _targetMs) * _sampleRate / 1000d));
                    if (silence > 0)
                    {
                        ulong audibleStart = checked(start + silence);
                        Require(ReplayRateFmod.SetDelay(_channel, audibleStart, 0, 1), "restore practice audio silence");
                        Require(FmodExports.GetDelay(_channel, out ulong accepted), "confirm practice audio silence");
                        if (accepted != audibleStart)
                            throw new InvalidOperationException("The practice audio offset was not accepted.");
                    }
                }
                _nativeResumeStart = start;
            }
            Require(FmodExports.GetPaused(_channel, out int paused), "confirm native practice resume");
            return paused == 0 && ReadClock() >= _nativeResumeStart.Value;
        }

        internal bool TryPauseNativeWorker(double chartMs)
        {
            var pause = Pause(chartMs);
            if (pause == PauseResult.Pending)
                return false;
            if (pause != PauseResult.Paused)
                throw new ChannelLostException("The native practice channel cannot pause at this position.");
            double seconds = _worker.IfceRef0343();
            if (!double.IsFinite(seconds))
                throw new InvalidOperationException("The native practice music clock is invalid.");
            _targetMs = chartMs;
            _nativeResumeStart = null;
            _worker.IfceRef0344(seconds);
            return true;
        }

        internal void ResumeNativeWorker(long timestamp)
        {
            RequireCurrent();
            if (!NativeWorkerPaused)
                throw new InvalidOperationException("The native practice music has not acknowledged pause.");
            _worker.IfceRef0345(new IfceRef0305 { IfceRef0306 = timestamp });
        }

        internal ReplayRateAudio.Output RateOutput
        {
            get
            {
                RequireCurrent();
                if (_rateOutput.System == IntPtr.Zero)
                    throw new InvalidOperationException("No audio output is bound to this replay.");
                return _rateOutput;
            }
        }

        internal bool IsCurrent =>
            GameScene.IfceRef0288()?.Pointer == _worker.Pointer && _worker.IfceRef0339?.IfceRef0340?.Pointer == _controller &&
            Marshal.ReadIntPtr(_controller, NativeLayoutCatalog.CustomSong.AudioChannel) == _channel &&
            Marshal.ReadIntPtr(_controller, NativeLayoutCatalog.CustomSong.AudioSound) == _sound;

        internal bool Owns(IntPtr controller, IntPtr channel) =>
            controller == _controller && channel == _channel && IsCurrent;

        internal PauseResult Pause(double chartMs)
        {
            _scheduled = false;
            _atEnd = chartMs - _offsetMs >= _lengthMs;
            if (!IsCurrent)
                return PauseResult.Lost;
            if (_waitingForNativeStart)
            {
                var audio = _worker.IfceRef0339;
                // The native start writes these fields after setting delay and unpausing.
                // A freshly rebuilt scene skips that native start and already has a paused channel.
                if (audio == null || !audio.IfceRef0341 || audio.IfceRef0342 < 0)
                    return PauseResult.Pending;
                _waitingForNativeStart = false;
            }

            int check = FmodExports.GetPaused(_channel, out int paused);
            if (check == InvalidChannel && _atEnd)
                return PauseResult.SourceEnded;
            Require(check, "read pause state");
            if (paused == 0)
            {
                int result = FmodExports.SetPaused(_channel, true);
                if (result == InvalidChannel && _atEnd)
                    return PauseResult.SourceEnded;
                Require(result, "pause channel");
                Require(FmodExports.GetPaused(_channel, out paused), "confirm channel pause");
                if (paused == 0)
                    throw new InvalidOperationException("Replay audio did not accept pause.");
            }
            return IsCurrent ? PauseResult.Paused : PauseResult.Lost;
        }

        internal void Prepare(double targetMs)
        {
            var pause = Pause(targetMs);
            if (pause == PauseResult.Lost) throw new ChannelLostException("Replay audio handle is unavailable while preparing.");
            if (pause == PauseResult.Pending) throw new InvalidOperationException("The replay's native audio start is pending.");
            _targetMs = targetMs;
            _sourceMs = Math.Max(0d, targetMs - _offsetMs);
            _silenceFrames = checked((ulong)Math.Round(Math.Max(0d, _offsetMs - targetMs) * _sampleRate / 1000d));
            _startDsp = 0;
            if (!_atEnd)
                Require(FmodExports.SetPosition(_channel, (uint)Math.Round(Math.Min(_sourceMs, _lengthMs - 1d)), TimeUnitMs),
                    "position paused channel");
        }

        internal bool Prepared()
        {
            RequireCurrent();
            if (_atEnd)
                return true;
            Require(FmodExports.GetPaused(_channel, out int paused), "confirm pause");
            if (paused == 0)
                return false;
            Require(FmodExports.GetPosition(_channel, out uint position, TimeUnitMs), "confirm source position");
            return Math.Abs(position - _sourceMs) < 2d;
        }

        internal void Schedule(double? endMs = null, double leadInMs = 0d)
        {
            RequireCurrent();
            if (_scheduled)
                throw new InvalidOperationException("Playback was already scheduled for this position.");
            _leadInFrames = checked((ulong)Math.Round(leadInMs * _sampleRate / 1000d));
            if (_atEnd)
            {
                _startDsp = checked(ReadClock() + _leadInFrames);
                _scheduled = true;
                return;
            }
            if (!Prepared())
                throw new InvalidOperationException("Replay audio moved before it could be scheduled.");
            ulong start = checked(ReadClock() + Math.Max(4ul * _buffer, (ulong)_sampleRate / 10) + _leadInFrames);
            ulong audibleStart = checked(start + _silenceFrames);
            ulong stop = endMs is double end
                ? checked(start + (ulong)Math.Ceiling(Math.Max(0d, end - _targetMs) * _sampleRate / 1000d)) : 0;
            if (stop == 0 || stop > audibleStart)
            {
                Require(ReplayRateFmod.SetDelay(_channel, audibleStart, stop, stop == 0 ? 1 : 0), "schedule channel");
                Require(FmodExports.GetDelay(_channel, out ulong accepted, out ulong acceptedEnd), "confirm channel schedule");
                if (accepted != audibleStart || acceptedEnd != stop || ReadClock() >= start - _leadInFrames)
                    throw new InvalidOperationException("The gameplay audio schedule was not safely accepted.");
                RequireCurrent();
                Require(FmodExports.SetPaused(_channel, false), "resume channel");
            }
            _startDsp = start;
            _scheduled = true;
        }

        internal bool TryGetTime(out double chartMs) =>
            TryGetTime(out chartMs, out _, includeLeadIn: false);

        internal bool TryGetPracticeTime(out double chartMs, out double remainingLeadMs) =>
            TryGetTime(out chartMs, out remainingLeadMs, includeLeadIn: true);

        private bool TryGetTime(out double chartMs, out double remainingLeadMs, bool includeLeadIn)
        {
            chartMs = _targetMs;
            remainingLeadMs = 0d;
            if (!_scheduled)
                return false;
            ulong now = ReadClock();
            if (now < _startDsp)
            {
                if (!includeLeadIn || now < _startDsp - _leadInFrames)
                    return false;
                remainingLeadMs = (_startDsp - now) * 1000d / _sampleRate;
                chartMs -= remainingLeadMs;
                return true;
            }
            chartMs += (now - _startDsp) * 1000d / _sampleRate;
            return true;
        }

        private ulong ReadClock()
        {
            RequireCurrent();
            if (FmodExports.GetGroupClock(_group, out ulong clock) != 0)
                throw new InvalidOperationException("The replay DSP clock is unavailable.");
            return clock;
        }

        private void RequireCurrent()
        {
            if (!IsCurrent)
                throw new ChannelLostException("The replay gameplay audio owner changed.");
        }

        private static void Require(int result, string operation)
        {
            if (result == InvalidChannel)
                throw new ChannelLostException($"Replay FMOD {operation} returned {result} (invalid channel).");
            if (result != 0)
                throw new InvalidOperationException($"Replay FMOD {operation} returned {result}.");
        }
    }
}
