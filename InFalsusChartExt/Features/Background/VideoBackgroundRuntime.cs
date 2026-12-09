using System;
using System.IO;
using System.Threading;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Video;

namespace InFalsusChartExt
{
    /// <summary>Owns the decoder for one chart. Its texture is borrowed by the background material.</summary>
    internal sealed class VideoBackgroundRuntime : IDisposable
    {
        private readonly int _generation = ChartExtState.ChartGeneration;
        private readonly string _chartKey = ChartExtState.LastChartName;
        private readonly string _path;
        private readonly double _deadline;
        private GameObject _root;
        private VideoPlayer _player;
        private VideoPlayer.ErrorEventHandler _error;
        private string _failure;
        private bool _playRequested;

        internal Texture PublishedTexture { get; set; }
        internal string Failure => Volatile.Read(ref _failure);
        internal bool TimedOut => Time.realtimeSinceStartupAsDouble >= _deadline;

        private VideoBackgroundRuntime(string path)
        {
            _path = path;
            _deadline = Time.realtimeSinceStartupAsDouble + 12;
        }

        internal bool Matches(string path) =>
            _generation == ChartExtState.ChartGeneration &&
            string.Equals(_chartKey, ChartExtState.LastChartName, StringComparison.Ordinal) &&
            string.Equals(_path, path, StringComparison.OrdinalIgnoreCase);

        internal static VideoBackgroundRuntime TryPrepare(string path)
        {
            if (!File.Exists(path)) return null;
            var video = new VideoBackgroundRuntime(path);
            try
            {
                video._root = new GameObject("IFCE_BackgroundVideo");
                UnityEngine.Object.DontDestroyOnLoad(video._root);
                var player = video._root.AddComponent<VideoPlayer>();
                video._player = player;
                player.playOnAwake = false;
                player.source = VideoSource.Url;
                player.renderMode = VideoRenderMode.APIOnly;
                player.isLooping = true;
                player.audioOutputMode = VideoAudioOutputMode.None;
                player.url = new Uri(path).AbsoluteUri;
                video._error = DelegateSupport.ConvertDelegate<VideoPlayer.ErrorEventHandler>(
                    new Action<VideoPlayer, string>((_, message) =>
                        Volatile.Write(ref video._failure, message ?? "video decoder error")));
                player.add_errorReceived(video._error);
                player.Prepare();
                return video;
            }
            catch (Exception error)
            {
                ChartExtMod.Log.Warning("[ChartExt] background video prepare failed: " + error.Message);
                video.Dispose();
                return null;
            }
        }

        internal bool TryGetFrame(out Texture frame, out float width, out float height)
        {
            frame = null;
            width = height = 0;
            if (_player == null || !_player.isPrepared)
                return false;
            if (!_playRequested)
            {
                _player.Play();
                _playRequested = true;
            }
            if (_player.frame < 0 || _player.texture is not Texture decoded || decoded == null ||
                decoded.width <= 0 || decoded.height <= 0)
                return false;

            uint numerator = _player.pixelAspectRatioNumerator;
            uint denominator = _player.pixelAspectRatioDenominator;
            width = decoded.width * (numerator != 0 && denominator != 0 ? (float)numerator / denominator : 1f);
            height = decoded.height;
            frame = decoded;
            return float.IsFinite(width) && width > 0f;
        }

        public void Dispose()
        {
            PublishedTexture = null;
            var player = _player;
            _player = null;
            if (player != null)
            {
                try { if (_error != null) player.remove_errorReceived(_error); } catch { }
                try { player.Stop(); } catch { }
            }
            _error = null;
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
        }
    }
}
