using System;
using System.Runtime.InteropServices;
using InFalsusChartExt.CustomSong.Audio;
#if MELONLOADER
using Il2Cpp_J;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.NativeTime;
#elif BEPINEX
using _J;
using ifapp.Game.Scenes;
using ifapp.NativeTime;
#endif

namespace InFalsusChartExt
{
    /// <summary>Owns the timing of one replay's actual gameplay music channel.</summary>
    internal sealed class ReplaySeekAudio
    {
        private const uint TimeUnitMs = 1;
        private readonly _Dg _worker;
        private readonly IntPtr _controller, _channel, _sound, _group;
        private readonly int _sampleRate;
        private readonly uint _buffer;
        private readonly double _lengthMs, _offsetMs;
        private ulong _oldDelay, _startDsp, _silenceFrames;
        private double _targetMs, _sourceMs;
        private bool _atEnd, _scheduled;
        private readonly ReplayRateAudio.Output _rateOutput;

        private ReplaySeekAudio(_Dg worker, IntPtr controller, IntPtr sound, IntPtr channel,
            IntPtr group, int sampleRate, uint buffer, uint length, double offsetMs, ReplayRateAudio.Output rateOutput)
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
        }

        internal static ReplaySeekAudio TryCapture(bool custom)
        {
            var worker = GameScene._nk();
            if (worker == null || !worker._GiA())
                return null;
            var controller = worker._bvA?._iwA;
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
                custom && ChartExtState.HasAudioOffset ? ChartExtState.AudioOffsetMs : 0, output);
        }

        internal double OffsetMs => _offsetMs;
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
            GameScene._nk()?.Pointer == _worker.Pointer && _worker._bvA?._iwA?.Pointer == _controller &&
            Marshal.ReadIntPtr(_controller, NativeLayoutCatalog.CustomSong.AudioChannel) == _channel &&
            Marshal.ReadIntPtr(_controller, NativeLayoutCatalog.CustomSong.AudioSound) == _sound;

        internal bool Owns(IntPtr controller, IntPtr channel) =>
            controller == _controller && channel == _channel && IsCurrent;

        internal void Pause(double chartMs)
        {
            RequireCurrent();
            _scheduled = false;
            _atEnd = chartMs - _offsetMs >= _lengthMs;
            if (!_atEnd)
            {
                double source = FmodExports.GetPosition(_channel, out uint position, TimeUnitMs) == 0
                    ? position : Math.Clamp(chartMs - _offsetMs, 0d, _lengthMs);
                _worker._hiA(source / 1000d);
            }
        }

        internal bool Paused()
        {
            RequireCurrent();
            return _atEnd || FmodExports.GetPaused(_channel, out int paused) == 0 && paused != 0;
        }

        internal void Prepare(double targetMs)
        {
            RequireCurrent();
            _targetMs = targetMs;
            _sourceMs = Math.Max(0d, targetMs - _offsetMs);
            _atEnd = _sourceMs >= _lengthMs;
            _silenceFrames = checked((ulong)Math.Round(Math.Max(0d, _offsetMs - targetMs) * _sampleRate / 1000d));
            _scheduled = false;
            _startDsp = 0;
            if (!_atEnd)
                _worker._hiA(_sourceMs / 1000d);
        }

        internal bool Prepared()
        {
            if (!Paused())
                return false;
            return _atEnd || FmodExports.GetPosition(_channel, out uint position, TimeUnitMs) == 0 &&
                Math.Abs(position - _sourceMs) < 2d;
        }

        internal void Schedule()
        {
            RequireCurrent();
            if (_scheduled)
                throw new InvalidOperationException("Playback was already scheduled for this position.");
            _scheduled = true;
            if (_atEnd)
            {
                _startDsp = ReadClock();
                return;
            }
            if (FmodExports.GetDelay(_channel, out _oldDelay) != 0)
                throw new InvalidOperationException("Cannot read gameplay audio scheduling.");
            double lead = Math.Max(.10, 4d * _buffer / _sampleRate) + (double)_silenceFrames / _sampleRate;
            long timestamp = NativeStopwatch.GetTimestamp() + checked((long)Math.Ceiling(lead * NativeStopwatch.Frequency));
            _worker._HiA(new _gg { _hwA = timestamp });
        }

        internal bool AcceptSchedule()
        {
            RequireCurrent();
            if (!_scheduled || _startDsp != 0)
                return _scheduled;
            if (FmodExports.GetDelay(_channel, out ulong accepted) != 0 ||
                accepted == 0 || accepted == _oldDelay ||
                FmodExports.GetPaused(_channel, out int paused) != 0 || paused != 0)
                return false;
            if (accepted < _silenceFrames || ReadClock() >= accepted)
                throw new InvalidOperationException("The gameplay audio schedule was received too late.");
            if (FmodExports.GetPosition(_channel, out uint position, TimeUnitMs) != 0 ||
                Math.Abs(position - _sourceMs) >= 2d)
                throw new InvalidOperationException("The gameplay audio worker changed the prepared source position.");
            _startDsp = accepted - _silenceFrames;
            return true;
        }

        internal bool TryGetTime(out double chartMs)
        {
            chartMs = _targetMs;
            if (!_scheduled)
                return false;
            ulong now = ReadClock();
            if (now < _startDsp)
                return false;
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
                throw new InvalidOperationException("The replay gameplay audio owner changed.");
        }
    }
}
