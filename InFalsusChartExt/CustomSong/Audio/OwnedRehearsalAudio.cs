using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace InFalsusChartExt.CustomSong.Audio
{
    internal sealed unsafe class OwnedRehearsalAudio : IDisposable
    {
        private readonly struct DecodeResult
        {
            internal readonly RehearsalPcm Pcm;
            internal readonly string Error;

            internal DecodeResult(RehearsalPcm pcm, string error)
            {
                Pcm = pcm;
                Error = error;
            }
        }
        private static int _decoderActive;
        private readonly CancellationTokenSource _cancel;
        private Task<DecodeResult> _preparation;
        private IntPtr _sound;
        private IntPtr _channel;
        private uint _durationMs;

        private OwnedRehearsalAudio(string path, IDisposable lease)
        {
            _cancel = new CancellationTokenSource();
            var token = _cancel.Token;
            _preparation = Task.Run(() =>
            {
                try { return new DecodeResult(RehearsalPcmDecoder.Read(path, token), null); }
                catch (OperationCanceledException) { return new DecodeResult(null, null); }
                catch (Exception error) { return new DecodeResult(null, error.Message); }
                finally
                {
                    Interlocked.Exchange(ref _decoderActive, 0);
                    lease.Dispose();
                }
            });
        }

        internal static OwnedRehearsalAudio Prepare(string path, Func<IDisposable> acquireLease)
        {
            if (!OperatingSystem.IsWindows() || Interlocked.CompareExchange(ref _decoderActive, 1, 0) != 0)
                return null;
            IDisposable lease = null;
            try
            {
                lease = acquireLease();
                return new OwnedRehearsalAudio(path, lease);
            }
            catch
            {
                Interlocked.Exchange(ref _decoderActive, 0);
                lease?.Dispose();
                throw;
            }
        }

        internal bool Preparing => _preparation is { IsCompleted: false };

        internal string OpenPaused()
        {
            var preparation = _preparation;
            _preparation = null;
            if (preparation == null) return null;
            if (!preparation.IsCompleted)
            {
                _cancel.Cancel();
                return "Embedded audio preparation exceeded the video preparation window";
            }
            var result = preparation.GetAwaiter().GetResult();
            var pcm = result.Pcm;
            if (pcm == null) return result.Error;

            try
            {
                if (!TryReadGameOutput(out var system, out var group))
                    return "The native rehearsal audio group is unavailable";
                FmodExports.PrepareSoundLifecycle();
                var info = new SoundInfo
                {
                    Size = sizeof(SoundInfo),
                    Length = (uint)pcm.Length,
                    Channels = pcm.Channels,
                    Frequency = pcm.SampleRate,
                    Format = 2, // FMOD_SOUND_FORMAT_PCM16
                };
                const uint mode = 8 | 256 | 2048 | 4096; // 2D, CREATESAMPLE, OPENMEMORY, OPENRAW
                fixed (byte* source = pcm.Buffer)
                    Require(FmodExports.CreatePcmSound(system, (IntPtr)source, mode, (IntPtr)(&info), out _sound));
                Require(FmodExports.Play(system, _sound, group, true, out _channel));
                _durationMs = (uint)(1000L * pcm.Length / (2L * pcm.Channels * pcm.SampleRate));
                return null;
            }
            catch (Exception error)
            {
                ReleasePlayback();
                return error.Message;
            }
        }

        internal void Start(double videoTime)
        {
            if (_channel == IntPtr.Zero || !double.IsFinite(videoTime)) return;
            uint offset = (uint)Math.Clamp(videoTime * 1000d, 0, uint.MaxValue);
            if (offset >= _durationMs)
            {
                ReleasePlayback();
                return;
            }
            if (offset != 0) Require(FmodExports.SetPosition(_channel, offset, 1));
            Require(FmodExports.SetPaused(_channel, false));
        }

        public void Dispose()
        {
            _cancel.Cancel();
            _cancel.Dispose();
            _preparation = null;
            ReleasePlayback();
        }

        private void ReleasePlayback()
        {
            try
            {
                if (_channel != IntPtr.Zero) FmodExports.Stop(_channel);
            }
            finally
            {
                _channel = IntPtr.Zero;
                if (_sound != IntPtr.Zero) FmodExports.Release(_sound);
                _sound = IntPtr.Zero;
            }
        }

        private static bool TryReadGameOutput(out IntPtr system, out IntPtr group)
        {
            // _IF._oGA selects _DtA._aTA for the group used by the native boss intro.
            Type type = typeof(IfceRef0002.IfceRef0033);
            object selectedGroups = ReadMember(type, "IfceLookup0069", null);
            system = ReadMember(type, "IfceLookup0067", null) is Il2CppFMOD.System native ? native.handle : IntPtr.Zero;
            group = selectedGroups != null &&
                ReadMember(selectedGroups.GetType(), "IfceLookup0070", selectedGroups) is Il2CppFMOD.ChannelGroup target
                ? target.handle : IntPtr.Zero;
            return system != IntPtr.Zero && group != IntPtr.Zero;
        }

        private static object ReadMember(Type type, string name, object target)
        {
            const BindingFlags visibility = BindingFlags.Public | BindingFlags.NonPublic;
            BindingFlags scope = visibility | (target == null ? BindingFlags.Static : BindingFlags.Instance);
            return type.GetProperty(name, scope)?.GetValue(target) ?? type.GetField(name, scope)?.GetValue(target);
        }

        private static void Require(int result)
        {
            if (result != 0) throw new InvalidOperationException($"FMOD rehearsal audio returned {result}");
        }

        // Steam x64 FMOD 2.03.09 FMOD_CREATESOUNDEXINFO. All unused fields are zero.
        [StructLayout(LayoutKind.Sequential, Size = 224)]
        private struct SoundInfo
        {
            internal int Size;
            internal uint Length;
            internal uint FileOffset;
            internal int Channels, Frequency, Format;
        }
    }
}
