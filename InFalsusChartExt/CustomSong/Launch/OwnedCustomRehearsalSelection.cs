using System;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    // A custom replay visit returns input to the original difficulty and Play controls.
    internal sealed class OwnedCustomRehearsalSelection : IDisposable
    {
        private readonly SongSelectScene _source;
        private readonly ushort _song;
        private readonly long _generation;
        private readonly int _handle;
        private OwnedRehearsalBanner _banner;
        private bool _holdsInput;

        internal OwnedCustomRehearsalSelection(SongSelectScene source, ushort song, long generation,
            bool showNormalBanner)
        {
            _source = source;
            _song = song;
            _generation = generation;
            _handle = source.gameObject.scene.handle;
            if (showNormalBanner && OwnedCustomLibraryMenuFlow.InputHeadIs(source) && !source.DisableInputEvents)
            {
                _banner = OwnedRehearsalBanner.TryBegin(boss: false);
                if (_banner != null)
                {
                    source.DisableInputEvents = true;
                    _holdsInput = true;
                }
            }
        }

        internal bool IsCurrent(SongSelectScene source, ushort song) =>
            StoryTransitionLaunchRuntime.StoryReplayMode &&
            _source != null && _source == source && _song == song &&
            _generation == CustomSongRuntime.ValidatedGeneration && _source._sr.Value == _song &&
            _source.gameObject.activeInHierarchy && _source.gameObject.scene.handle == _handle;

        internal bool Ready => _banner == null;

        internal bool Tick()
        {
            if (!IsCurrent(_source, _song)) return false;
            if (_banner?.Finished() == true) Dispose();
            return true;
        }

        public void Dispose()
        {
            _banner?.Dispose();
            _banner = null;
            if (!_holdsInput) return;
            _holdsInput = false;
            if (_source != null && _source.gameObject.scene.handle == _handle && _source.DisableInputEvents)
                _source.DisableInputEvents = false;
        }
    }
}
