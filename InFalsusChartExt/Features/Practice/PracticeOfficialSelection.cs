using System;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>Captures an available song and difficulty from the live official selector.</summary>
    internal sealed class PracticeOfficialSelection
    {
        private const string GameHash = "0314ADAEDF482BB9C3D8D300B69E1FA47235AAF618033C03BD631ADE567AB98F";
        private const string MetadataHash = "6232B6F50ED7FA3962BB2F69203F05E4AC919AED1441A0C5C412B69A3749BBB0";

        private readonly int _instance, _sceneHandle;
        private readonly ushort _songId;
        private readonly string _baseName;
        private readonly int _slot;

        private PracticeOfficialSelection(SongSelectScene scene, ushort songId, string baseName, int slot)
        {
            SourceScene = scene;
            _instance = scene.GetInstanceID();
            _sceneHandle = scene.gameObject.scene.handle;
            _songId = songId;
            _baseName = baseName;
            _slot = slot;
        }

        internal SongSelectScene SourceScene { get; }

        internal static bool CanOffer(SongSelectScene scene) => TryRead(scene, out _, out _, out _);

        internal static bool TryCapture(SongSelectScene scene, out PracticeOfficialSelection selection)
        {
            selection = null;
            if (!TryRead(scene, out ushort songId, out string baseName, out int slot))
                return false;
            selection = new PracticeOfficialSelection(scene, songId, baseName, slot);
            return true;
        }

        internal bool TryPrepare(out PracticeOfficialChartSource source)
        {
            source = null;
            if (!IsCurrent() || !PracticeOfficialChartSource.TryRead(_baseName, _slot, out var prepared))
                return false;

            try
            {
                if (!IsCurrent())
                    return false;
                source = prepared;
                return true;
            }
            finally
            {
                if (source == null)
                    prepared.Dispose();
            }
        }

        private bool IsCurrent() =>
            TryRead(SourceScene, out ushort songId, out string baseName, out int slot) &&
            SourceScene.GetInstanceID() == _instance && SourceScene.gameObject.scene.handle == _sceneHandle &&
            songId == _songId && slot == _slot && string.Equals(baseName, _baseName, StringComparison.Ordinal);

        private static bool TryRead(SongSelectScene scene, out ushort songId, out string baseName, out int slot)
        {
            slot = -1;
            songId = default;
            baseName = null;
            var build = BuildProfile.Current;
            if (!string.Equals(build?.GameAssemblyHash, GameHash, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(build?.MetadataHash, MetadataHash, StringComparison.OrdinalIgnoreCase) ||
                !PracticeCustomSelection.TryReadSelectedSlot(scene, out songId, out baseName, out var difficulty) ||
                string.IsNullOrEmpty(baseName) || CustomSongRuntime.TryGetSongByRuntimeId(songId, out _))
                return false;

            slot = ((byte)difficulty) switch
            {
                1 => 0,
                2 => 1,
                4 => 2,
                8 => 3,
                _ => -1,
            };
            return slot >= 0 && scene._sN();
        }
    }
}
