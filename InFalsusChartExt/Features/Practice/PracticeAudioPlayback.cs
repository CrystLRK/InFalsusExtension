using System;
using System.Runtime.InteropServices;
using InFalsusChartExt.CustomSong.Audio;

namespace InFalsusChartExt
{
    // A practice attempt owns the stream, channel, compensating DSP and group.
    // The system passed by the host is borrowed and left running on disposal.
    internal sealed class PracticeAudioPlayback : IDisposable
    {
        private const uint LoopOff2D = 0x09;
        private const uint AccurateTime = 0x4000;
        private const uint PcmTimeUnit = 2;
        private const int PitchShiftDsp = 13;
        private const int PitchMultiplierParameter = 0;
        private const int DspHeadIndex = -1;

        private IntPtr _group;
        private IntPtr _sound;
        private IntPtr _channel;
        private IntPtr _pitchShift;
        private bool _pitchAttached;

        private PracticeAudioPlayback() { }

        internal static bool TryStart(IntPtr system, string path, PracticeSelection selection,
            int audioOffsetMs, int pitchLatencyFrames, out PracticeAudioPlayback playback,
            out PracticeAudioClock clock, out string error)
            => TryStartSource(system, PracticeAudioAsset.LocalFile(path), selection, audioOffsetMs,
                pitchLatencyFrames, out playback, out clock, out error);

        internal static bool TryStartSource(IntPtr system, PracticeAudioAsset asset, PracticeSelection selection,
            int audioOffsetMs, int pitchLatencyFrames, out PracticeAudioPlayback playback,
            out PracticeAudioClock clock, out string error)
        {
            playback = null;
            clock = default;
            error = null;
            if (system == IntPtr.Zero || !asset.IsAvailable || pitchLatencyFrames < 0)
            {
                error = "Practice audio inputs are unavailable.";
                return false;
            }

            var candidate = new PracticeAudioPlayback();
            try
            {
                FmodExports.PrepareSoundLifecycle();
                clock = candidate.Start(system, asset, selection, audioOffsetMs, pitchLatencyFrames);
                playback = candidate;
                return true;
            }
            catch (Exception failure) when (IsAudioFailure(failure))
            {
                error = failure.Message;
                return false;
            }
            finally
            {
                if (playback == null)
                    candidate.Dispose();
            }
        }

        internal static bool TryGetDurationMs(IntPtr system, string path, out double durationMs, out string error)
            => TryGetSourceDurationMs(system, PracticeAudioAsset.LocalFile(path), out durationMs, out error);

        internal static bool TryGetSourceDurationMs(IntPtr system, PracticeAudioAsset asset,
            out double durationMs, out string error)
        {
            durationMs = 0;
            error = null;
            if (system == IntPtr.Zero || !asset.IsAvailable)
            {
                error = "Practice audio inputs are unavailable.";
                return false;
            }

            IntPtr sound = IntPtr.Zero;
            try
            {
                FmodExports.PrepareSoundLifecycle();
                OpenStream(system, asset, out sound);
                var (frames, sampleRate) = ReadSourceFormat(sound);
                durationMs = frames * 1000.0 / sampleRate;
                return true;
            }
            catch (Exception failure) when (IsAudioFailure(failure))
            {
                error = failure.Message;
                return false;
            }
            finally
            {
                if (sound != IntPtr.Zero)
                    FmodExports.Release(sound);
            }
        }

        private PracticeAudioClock Start(IntPtr system, PracticeAudioAsset asset, PracticeSelection selection,
            int audioOffsetMs, int pitchLatencyFrames)
        {
            Require(Native.FMOD_System_GetSoftwareFormat(system, out int sampleRate, out _, out _),
                "get the practice mixer format");
            Require(Native.FMOD_System_GetDSPBufferSize(system, out uint blockFrames, out _),
                "get the practice mixer block size");
            if (sampleRate <= 0 || blockFrames == 0)
                throw new InvalidOperationException("The practice mixer clock is unavailable.");

            Require(Native.FMOD_System_GetMasterChannelGroup(system, out IntPtr master),
                "read the master channel group");
            Require(Native.FMOD_System_CreateChannelGroup(system, "IFCE Practice", out _group),
                "create the practice channel group");
            Require(Native.FMOD_ChannelGroup_AddGroup(master, _group, 1, IntPtr.Zero),
                "connect the practice channel group");

            OpenStream(system, asset, out _sound);
            var (clipFrames, sourceRate) = ReadSourceFormat(_sound);

            double rate = selection.PlaybackRate;
            double start = selection.SeekTimeMs;
            double waitMs = Math.Max(0, audioOffsetMs - start);
            double sourceFrame = Math.Max(0, start - audioOffsetMs) * (sourceRate / 1000.0);
            bool hasAudio = sourceFrame < clipFrames && waitMs < selection.RangeEndMs - start;
            if (hasAudio)
            {
                Require(FmodExports.Play(system, _sound, _group, true, out _channel),
                    "create the practice channel");
                Require(FmodExports.SetPosition(_channel, (uint)sourceFrame, PcmTimeUnit),
                    "seek the practice channel");
                if (rate != 1)
                    AttachPitchShift(system, (float)rate, sourceRate);
            }

            if (!TryGetOutputFrame(out long now))
                throw new InvalidOperationException("The practice channel group clock is unavailable.");
            int pitchDelay = hasAudio && rate != 1 ? pitchLatencyFrames : 0;
            long chartOrigin = checked(now + 3L * blockFrames + pitchDelay);
            if (!PracticeAudioClock.TryCreate(start, chartOrigin, 0, sampleRate, rate, out var chartClock))
                throw new InvalidOperationException("The practice chart clock is invalid.");

            if (hasAudio)
            {
                double outputFramesPerChartMs = sampleRate / (1000.0 * rate);
                long endFrame = checked(chartOrigin + (long)Math.Ceiling(
                    (selection.RangeEndMs - start) * outputFramesPerChartMs));
                long playFrame = checked(chartOrigin + (long)Math.Ceiling(
                    waitMs * outputFramesPerChartMs) - pitchDelay);
                Require(Native.FMOD_Channel_SetDelay(_channel, (ulong)playFrame, (ulong)endFrame, 0),
                    "schedule the practice audio interval");
                Require(FmodExports.SetPaused(_channel, false), "arm the practice channel");
            }

            return chartClock;
        }

        private static unsafe void OpenStream(IntPtr system, PracticeAudioAsset asset, out IntPtr sound)
        {
            var info = new StreamInfo
            {
                Size = sizeof(StreamInfo),
                FileUserData = (IntPtr)unchecked((long)asset.FileContext),
                IgnoreSystemFilesystem = asset.IsOfficial ? 0 : 1,
            };
            const uint ignoreTagsAndSaveMemory = 0x0A000000;
            uint mode = LoopOff2D | AccurateTime | (asset.IsOfficial ? ignoreTagsAndSaveMemory : 0u);
            Require(Native.FMOD_System_CreateStream(system, asset.Path ?? string.Empty,
                mode, (IntPtr)(&info), out sound),
                "open the practice audio stream");
        }

        [StructLayout(LayoutKind.Explicit, Size = 224)]
        private struct StreamInfo
        {
            [FieldOffset(0)] internal int Size;
            [FieldOffset(0xA8)] internal IntPtr FileUserData;
            [FieldOffset(0xC8)] internal int IgnoreSystemFilesystem;
        }

        private static (uint Frames, float SampleRate) ReadSourceFormat(IntPtr sound)
        {
            Require(FmodExports.GetLength(sound, out uint frames, PcmTimeUnit), "read the practice audio duration");
            Require(Native.FMOD_Sound_GetDefaults(sound, out float rate, out _), "read the practice source format");
            if (frames == 0 || !float.IsFinite(rate) || rate <= 0)
                throw new InvalidOperationException("The practice source duration is unavailable.");
            return (frames, rate);
        }

        private void AttachPitchShift(IntPtr system, float rate, float sourceRate)
        {
            Require(Native.FMOD_Channel_SetFrequency(_channel, rate * sourceRate),
                "set the practice playback rate");
            Require(Native.FMOD_System_CreateDSPByType(system, PitchShiftDsp, out _pitchShift),
                "create the practice pitch compensation");
            Require(Native.FMOD_DSP_SetParameterFloat(_pitchShift, PitchMultiplierParameter, 1f / rate),
                "set the practice pitch compensation");
            Require(Native.FMOD_Channel_AddDSP(_channel, DspHeadIndex, _pitchShift),
                "attach the practice pitch compensation");
            _pitchAttached = true;
        }

        internal bool TryGetOutputFrame(out long value)
        {
            value = default;
            if (_group == IntPtr.Zero ||
                Native.FMOD_ChannelGroup_GetDSPClock(_group, out ulong frame, out _) != 0 ||
                frame > long.MaxValue)
                return false;
            value = (long)frame;
            return true;
        }

        public void Dispose()
        {
            if (_channel != IntPtr.Zero)
            {
                if (_pitchAttached)
                    Native.FMOD_Channel_RemoveDSP(_channel, _pitchShift);
                FmodExports.Stop(_channel);
                _pitchAttached = false;
                _channel = IntPtr.Zero;
            }
            if (_pitchShift != IntPtr.Zero)
            {
                Native.FMOD_DSP_Release(_pitchShift);
                _pitchShift = IntPtr.Zero;
            }
            if (_sound != IntPtr.Zero)
            {
                FmodExports.Release(_sound);
                _sound = IntPtr.Zero;
            }
            if (_group != IntPtr.Zero)
            {
                Native.FMOD_ChannelGroup_Release(_group);
                _group = IntPtr.Zero;
            }
        }

        private static void Require(int result, string operation)
        {
            if (result != 0)
                throw new InvalidOperationException($"FMOD could not {operation} ({result}).");
        }

        private static bool IsAudioFailure(Exception error) => error is InvalidOperationException ||
            error is OverflowException || error is EntryPointNotFoundException || error is DllNotFoundException ||
            error is BadImageFormatException || error is MissingMethodException;

        // Standard names exported by the same installed mixer as FmodExports.
        private static class Native
        {
            private const string Library = "fmodstudio.dll";

            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_System_GetSoftwareFormat(IntPtr system, out int rate, out int speakerMode, out int speakers);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_System_GetDSPBufferSize(IntPtr system, out uint frames, out int buffers);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_System_GetMasterChannelGroup(IntPtr system, out IntPtr group);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_System_CreateChannelGroup(IntPtr system, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, out IntPtr group);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_ChannelGroup_AddGroup(IntPtr group, IntPtr child, int propagateClock, IntPtr connection);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_ChannelGroup_GetDSPClock(IntPtr group, out ulong clock, out ulong parentClock);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_ChannelGroup_Release(IntPtr group);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_System_CreateStream(IntPtr system, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, uint mode, IntPtr info, out IntPtr sound);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_Sound_GetDefaults(IntPtr sound, out float rate, out int priority);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_Channel_SetFrequency(IntPtr channel, float rate);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_System_CreateDSPByType(IntPtr system, int type, out IntPtr dsp);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_DSP_SetParameterFloat(IntPtr dsp, int parameter, float value);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_Channel_AddDSP(IntPtr channel, int index, IntPtr dsp);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_Channel_RemoveDSP(IntPtr channel, IntPtr dsp);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_DSP_Release(IntPtr dsp);
            [DllImport(Library, ExactSpelling = true)]
            internal static extern int FMOD_Channel_SetDelay(IntPtr channel, ulong start, ulong end, int stopChannels);
        }
    }
}
