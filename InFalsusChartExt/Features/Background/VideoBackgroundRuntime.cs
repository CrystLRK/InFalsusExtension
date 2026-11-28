using System;
using UnityEngine;
using UnityEngine.Video;

namespace InFalsusChartExt
{
    /// <summary>
    /// Minimal MP4 background bridge. It keeps one VideoPlayer alive and uses
    /// its RenderTexture as the chart background material texture. The object is
    /// deliberately persistent; recreating video/render objects during chart
    /// transitions is more dangerous than stopping and reusing this one.
    /// </summary>
    internal static class VideoBackgroundRuntime
    {
        private static GameObject _object;
        private static VideoPlayer _player;
        private static RenderTexture _texture;
        private static string _path;
        private static bool _selected;
        private static int _generation = -1;
        private static string _chartKey;
        private static int _logs;
        private static int _errors;

        internal static RenderTexture OwnedTexture => _texture;
        internal static RenderTexture CurrentTexture =>
            _selected && _generation == ChartExtState.ChartGeneration &&
            string.Equals(_chartKey, ChartExtState.LastChartName, StringComparison.Ordinal)
                ? _texture : null;

        internal static Texture Ensure(string path)
        {
            bool createdResources = false;
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path))
                    return null;
                if (_object == null)
                {
                    _object = new GameObject("IFCE_BackgroundVideo");
                    createdResources = true;
                    UnityEngine.Object.DontDestroyOnLoad(_object);
                    _player = _object.AddComponent<VideoPlayer>();
                    _texture = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
                    {
                        name = "IFCE_BackgroundVideoTexture",
                        useMipMap = false,
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp,
                    };
                    _texture.Create();
                    _player.source = VideoSource.Url;
                    _player.renderMode = VideoRenderMode.RenderTexture;
                    _player.targetTexture = _texture;
                    _player.playOnAwake = false;
                    _player.isLooping = true;
                    _player.audioOutputMode = VideoAudioOutputMode.None;
                }
                if (!string.Equals(_path, path, StringComparison.OrdinalIgnoreCase))
                {
                    _player.Stop();
                    _player.url = new Uri(path).AbsoluteUri;
                    _player.Prepare();
                    _player.Play();
                    _path = path;
                    if (_logs++ < 8)
                        ChartExtMod.Log.Msg("[ChartExt] background video selected: " + path);
                }
                else if (!_player.isPlaying)
                {
                    _player.Play();
                }
                _selected = true;
                _generation = ChartExtState.ChartGeneration;
                _chartKey = ChartExtState.LastChartName;
                return _texture;
            }
            catch (Exception e)
            {
                if (createdResources)
                {
                    Dispose();
                }
                else
                {
                    Stop();
                }
                if (_errors++ < 10)
                    ChartExtMod.Log.Error("[ChartExt] background video failed: " + e);
                return null;
            }
        }

        internal static void Stop()
        {
            // Invalidate ownership even if the engine Stop call throws.
            _selected = false;
            _generation = -1;
            _chartKey = null;
            _path = null;
            try
            {
                if (_player != null) _player.Stop();
            }
            catch { }
        }

        internal static void Dispose()
        {
            Stop();
            try
            {
                if (_object != null)
                    UnityEngine.Object.Destroy(_object);
            }
            catch { }
            try
            {
                if (_texture != null)
                    UnityEngine.Object.Destroy(_texture);
            }
            catch { }
            _object = null;
            _player = null;
            _texture = null;
            _path = null;
        }
    }
}
