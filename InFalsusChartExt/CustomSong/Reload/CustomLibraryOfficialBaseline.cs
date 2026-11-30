using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InFalsusChartExt.CustomSong.Discovery;
#if MELONLOADER
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Data;
#elif BEPINEX
using ifapp.Game;
using ifapp.Game.Data;
#endif

namespace InFalsusChartExt
{
    /// <summary>Captured before the first custom append; never a snapshot of save progress.</summary>
    internal sealed class CustomLibraryOfficialBaseline
    {
        internal readonly Il2CppReferenceArray<SongInfo> Songs;
        internal readonly Il2CppReferenceArray<PackInfo> Packs;
        internal readonly Il2CppReferenceArray<SongJacketEntry> SongJackets;
        internal readonly Il2CppReferenceArray<SongDataChartJacketEntry> ChartJackets;
        internal readonly IntPtr SongDataIdentity, PackDataIdentity;
        private readonly SongData _songOwner;
        private readonly PackData _packOwner;

        internal CustomLibraryOfficialBaseline(SongData songs, PackData packs)
        {
            _songOwner = songs; _packOwner = packs;
            SongDataIdentity = songs.Pointer; PackDataIdentity = packs.Pointer;
            Songs = songs.allSongInfo ?? throw new InvalidOperationException("Official song array unavailable");
            Packs = packs.PackInfo ?? throw new InvalidOperationException("Official pack array unavailable");
            SongJackets = songs.songIdJacketMaterials ?? throw new InvalidOperationException("Official jacket array unavailable");
            ChartJackets = songs.chartIdJacketMaterials ?? throw new InvalidOperationException("Official chart jacket array unavailable");
        }

        internal void Validate(SongData songs, PackData packs, CustomLibraryPlan installed)
        {
            if (songs.Pointer != SongDataIdentity || packs.Pointer != PackDataIdentity || installed == null)
                throw new InvalidOperationException("Custom reload data owner changed");
            int ownedSongs = 0;
            foreach (CustomPackPlan pack in installed.Packs) ownedSongs = checked(ownedSongs + pack.Songs.Count);
            if (songs.allSongInfo.Length != Songs.Length + ownedSongs ||
                packs.PackInfo.Length != Packs.Length + installed.Packs.Count)
                throw new InvalidOperationException("Unknown library append owner; refusing custom reload");
            for (int i = 0; i < Songs.Length; i++)
            {
                SongInfo old = Songs[i], current = songs.allSongInfo[i];
                if ((old == null) != (current == null) || old != null &&
                    (old.Id.Value != current.Id.Value || !string.Equals(old.BaseName, current.BaseName, StringComparison.Ordinal)))
                    throw new InvalidOperationException("Official song identity changed during custom session");
            }
            for (int i = 0; i < Packs.Length; i++)
            {
                PackInfo old = Packs[i], current = packs.PackInfo[i];
                if ((old == null) != (current == null) || old != null &&
                    (old.Id.Value != current.Id.Value || !string.Equals(old.Slug, current.Slug, StringComparison.Ordinal)))
                    throw new InvalidOperationException("Official pack identity changed during custom session");
            }
            foreach (CustomPackPlan pack in installed.Packs)
            {
                if (pack.RuntimePackId < Packs.Length || pack.RuntimePackId >= packs.PackInfo.Length ||
                    !string.Equals(packs.PackInfo[pack.RuntimePackId].Slug, pack.Config.Id, StringComparison.Ordinal))
                    throw new InvalidOperationException("Installed custom pack ownership changed");
                foreach (CustomSongPlan song in pack.Songs)
                    if (song.RuntimeSongId < Songs.Length || song.RuntimeSongId >= songs.allSongInfo.Length ||
                        !string.Equals(songs.allSongInfo[song.RuntimeSongId].BaseName, song.BaseName, StringComparison.Ordinal))
                        throw new InvalidOperationException("Installed custom song ownership changed");
            }
            GC.KeepAlive(_songOwner); GC.KeepAlive(_packOwner);
        }
    }
}
