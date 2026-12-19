namespace InFalsusChartExt
{
    /// <summary>A local filename or a descriptor for the game's FMOD filesystem.</summary>
    internal readonly record struct PracticeAudioAsset(string Path, ulong FileContext)
    {
        internal static PracticeAudioAsset LocalFile(string path) => new(path, 0);

        internal static PracticeAudioAsset OfficialFile(int index, int fileDescriptor)
        {
            // The low 24 bits select the SAM member; mode 4 is the full song.
            const ulong fullSong = 4;
            ulong descriptor = (uint)fileDescriptor | (fullSong << 32);
            return new PracticeAudioAsset(null, ((uint)index & 0xFFFFFFu) | (descriptor << 24));
        }

        internal bool IsOfficial => FileContext != 0;
        internal bool IsAvailable => IsOfficial || !string.IsNullOrWhiteSpace(Path);
    }

    internal abstract class PracticeChartSource : System.IDisposable
    {
        internal abstract PracticeAudioAsset Audio { get; }
        internal abstract CustomSnapshotRoot Instantiate();
        public abstract void Dispose();
    }
}
