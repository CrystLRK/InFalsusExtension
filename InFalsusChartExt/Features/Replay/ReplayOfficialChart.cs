using System;
using System.Security.Cryptography;
using InFalsusChartExt.CustomSong.Install;
#if MELONLOADER
using Il2Cpp_b;
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Data;
#elif BEPINEX
using _b;
using ifapp.Game;
using ifapp.Game.Data;
#endif

namespace InFalsusChartExt
{
    internal sealed class ReplayOfficialChart
    {
        internal readonly ushort RuntimeSongId;
        internal readonly string Key;
        internal readonly ChartDifficultyFlag Difficulty;
        internal readonly ReplayTarget Target;
        internal readonly double FirstNoteMs;

        private ReplayOfficialChart(ushort runtimeSongId, string key, ChartDifficultyFlag difficulty,
            ReplayTarget target, double firstNoteMs)
        {
            RuntimeSongId = runtimeSongId;
            Key = key;
            Difficulty = difficulty;
            Target = target;
            FirstNoteMs = firstNoteMs;
        }

        internal static bool TryForPlayback(in ReplayTarget target, out ReplayOfficialChart chart)
        {
            chart = null;
            return target.Source == ReplaySongSource.Official && target.DifficultySlot < 4 &&
                TryFind(target.SongId, out var song) &&
                TryRead(song, (ChartDifficultyFlag)(1 << target.DifficultySlot), false, out chart);
        }

        internal static bool TryForRecording(_nG payload, ChartRuntimeFrame frame, out ReplayOfficialChart chart)
        {
            chart = null;
            if (payload == null || frame == null || frame.IsExtension ||
                (byte)payload._iYA != 3 || (byte)payload._IYA != 0 ||
                payload._GYA.underlyingValue != 0 || payload._HYA.Value != 0 ||
                !TryFind(payload._LYA.BaseName, out var song) || song.Id.Value != payload._LYA.Id.Value)
                return false;

            int slot = Slot(payload._mYA);
            return slot >= 0 &&
                string.Equals(frame.ChartKey, ChartKey(song.BaseName, slot), StringComparison.Ordinal) &&
                TryRead(song, payload._mYA, true, out chart);
        }

        internal bool Matches(_nG payload) => payload != null && payload._mYA == Difficulty &&
            payload._LYA.Id.Value == RuntimeSongId &&
            string.Equals(payload._LYA.BaseName, Target.SongId, StringComparison.Ordinal);

        internal bool TryGetPlayableSong(DataAccess access, out SongInfo song)
        {
            song = default;
            if (access?.PackData == null ||
                !ReplayNativeWatch.TryGetInstalledSong(access, RuntimeSongId, Target.SongId, out song))
                return false;
            var id = new SongId { Value = RuntimeSongId };
            var settings = Il2Cpp_K._NH._CEb;
            return settings != null &&
                (byte)settings._UoA(access, ref song, Difficulty, (Il2Cpp_K._nH)255) == 2 &&
                access.PackData._VkA(ref id);
        }

        private static bool TryFind(string name, out SongInfo song)
        {
            song = default;
            var songs = SongLibraryInstaller.OfficialBaseline?.Songs;
            if (songs == null || string.IsNullOrEmpty(name))
                return false;
            bool found = false;
            foreach (SongInfo candidate in songs)
            {
                if (candidate == null || !string.Equals(candidate.BaseName, name, StringComparison.Ordinal))
                    continue;
                if (found)
                    return false;
                song = candidate;
                found = true;
            }
            return found;
        }

        private static bool TryRead(SongInfo song, ChartDifficultyFlag difficulty, bool readFirstNote,
            out ReplayOfficialChart chart)
        {
            chart = null;
            int slot = Slot(difficulty);
            if (slot < 0)
                return false;
            string key = ChartKey(song.BaseName, slot);
            if (!InstalledChartMember.TryRead(key, out var bytes))
                return false;
            double first = double.PositiveInfinity;
            if (readFirstNote)
            {
                if (!Icp1Codec.TryDecode(bytes, key, out var data))
                    return false;
                foreach (var note in data.Notes)
                    if (note.Type is 1 or 2 or 4 or 5)
                        first = Math.Min(first, unchecked((int)note.StartMs));
                if (!double.IsFinite(first))
                    return false;
            }

            var profile = BuildProfile.Current;
            var version = ReplayVersions.WithJudgmentVersion(Convert.ToHexString(SHA256.HashData(bytes)),
                profile.GameAssemblyHash, profile.MetadataHash, ReplayVersions.VersionTwoRulesSha256);
            chart = new ReplayOfficialChart(song.Id.Value, key, difficulty,
                new ReplayTarget(ReplaySongSource.Official, song.BaseName, (byte)slot, version), first);
            return true;
        }

        private static string ChartKey(string baseName, int slot) => baseName + (char)('0' + slot) + ".spc";

        private static int Slot(ChartDifficultyFlag difficulty) => (byte)difficulty switch
        {
            1 => 0,
            2 => 1,
            4 => 2,
            8 => 3,
            _ => -1
        };
    }
}
