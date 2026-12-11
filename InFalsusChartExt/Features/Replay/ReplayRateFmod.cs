using System;
using System.Runtime.InteropServices;

namespace InFalsusChartExt
{
    // Matches the Windows x64 FMOD 2.03.09 layout used by the installed game.
    internal static class ReplayRateFmod
    {
        private const string Library = "fmodstudio.dll";
        internal const uint Pcm = 2;

        [StructLayout(LayoutKind.Explicit, Size = 224)]
        internal struct SoundInfo
        {
            [FieldOffset(0)] internal int Size;
            [FieldOffset(4)] internal uint Length;
            [FieldOffset(12)] internal int Channels;
            [FieldOffset(16)] internal int Frequency;
            [FieldOffset(20)] internal int Format;
            [FieldOffset(0xA8)] internal IntPtr FileContext;
            [FieldOffset(0xC8)] internal int IgnoreSystemFilesystem;
        }

        [DllImport(Library, EntryPoint = "FMOD5_System_CreateSound")]
        internal static extern int OpenDecode(IntPtr system, [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
            uint mode, ref SoundInfo info, out IntPtr sound);
        [DllImport(Library, EntryPoint = "FMOD5_Sound_GetFormat")]
        internal static extern int GetFormat(IntPtr sound, out int type, out int format, out int channels, out int bits);
        [DllImport(Library, EntryPoint = "FMOD5_Sound_GetDefaults")]
        internal static extern int GetDefaults(IntPtr sound, out float frequency, out int priority);
        [DllImport(Library, EntryPoint = "FMOD5_Sound_SeekData")]
        internal static extern int SeekDecode(IntPtr sound, uint frame);
        [DllImport(Library, EntryPoint = "FMOD5_Sound_ReadData")]
        internal static extern int ReadDecode(IntPtr sound, IntPtr buffer, uint bytes, out uint read);
        [DllImport(Library, EntryPoint = "FMOD5_System_CreateChannelGroup")]
        internal static extern int CreateGroup(IntPtr system, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, out IntPtr group);
        [DllImport(Library, EntryPoint = "FMOD5_ChannelGroup_AddGroup")]
        internal static extern int AddGroup(IntPtr parent, IntPtr child, int propagateClock, IntPtr connection);
        [DllImport(Library, EntryPoint = "FMOD5_ChannelGroup_Stop")]
        internal static extern int StopGroup(IntPtr group);
        [DllImport(Library, EntryPoint = "FMOD5_ChannelGroup_Release")]
        internal static extern int ReleaseGroup(IntPtr group);
        [DllImport(Library, EntryPoint = "FMOD5_Channel_GetVolume")]
        internal static extern int GetVolume(IntPtr channel, out float gain);
        [DllImport(Library, EntryPoint = "FMOD5_Channel_SetVolume")]
        internal static extern int SetVolume(IntPtr channel, float gain);
        [DllImport(Library, EntryPoint = "FMOD5_Channel_GetPriority")]
        internal static extern int GetPriority(IntPtr channel, out int priority);
        [DllImport(Library, EntryPoint = "FMOD5_Channel_SetPriority")]
        internal static extern int SetPriority(IntPtr channel, int priority);
        [DllImport(Library, EntryPoint = "FMOD5_Channel_IsVirtual")]
        internal static extern int IsVirtual(IntPtr channel, out int isVirtual);
        [DllImport(Library, EntryPoint = "FMOD5_Channel_SetDelay")]
        internal static extern int SetDelay(IntPtr channel, ulong start, ulong end, int stop);

        internal static void Require(int result, string action)
        {
            if (result != 0) throw new InvalidOperationException($"Replay FMOD {action} returned {result}.");
        }
    }
}
