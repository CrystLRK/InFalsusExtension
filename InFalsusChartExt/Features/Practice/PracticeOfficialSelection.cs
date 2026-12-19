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

        private readonly int _instance;
        private readonly SceneKey _sceneHandle;
        private readonly ushort _songId;
        private readonly string _baseName;
        private readonly int _slot;

        private PracticeOfficialSelection(SongSelectScene scene, ushort songId, string baseName, int slot)
        {
            SourceScene = scene;
            _instance = scene.GetInstanceID();
            _sceneHandle = scene.gameObject.scene.IdentityKey();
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
            SourceScene.GetInstanceID() == _instance && SourceScene.gameObject.scene.IdentityKey() == _sceneHandle &&
            songId == _songId && slot == _slot && string.Equals(baseName, _baseName, StringComparison.Ordinal);

        private static bool TryRead(SongSelectScene scene, out ushort songId, out string baseName, out int slot)
        {
            slot = -1;
            songId = default;
            baseName = null;
            var build = BuildProfile.Current;
            if (!build.SupportsFeature(VerifiedFeature.PracticeOfficialSelection) ||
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
            return slot >= 0 && scene.IfceRef0069();
        }
    }
}
