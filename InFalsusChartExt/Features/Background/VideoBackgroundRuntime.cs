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
        private VideoPlayer.EventHandler _seekCompleted;
        private VideoPlayer.FrameReadyEventHandler _frameReady;
        private bool _seekSeen, _targetFrameReady, _oldFrameEvents, _replaySeekActive;
        private bool _rateChanged, _beforeSkip;
        private float _beforeRate;

        internal Texture PublishedTexture { get; set; }
        internal string Failure => Volatile.Read(ref _failure);
        internal bool TimedOut => Time.realtimeSinceStartupAsDouble >= _deadline;
        internal string SourcePath => _path;

        internal bool TryReadReplayPhase(out double sourceSeconds, out double length)
        {
            sourceSeconds = length = 0;
            if (_player == null || !_player.isPrepared || _player.frame < 0 || PublishedTexture == null)
                return false;
            sourceSeconds = _player.time;
            length = _player.length;
            return double.IsFinite(sourceSeconds) && double.IsFinite(length) && length > 0d;
        }

        internal void ApplyReplayRate(float rate)
        {
            if (_player == null || !_player.isPrepared)
                throw new InvalidOperationException("The replay video is not ready.");
            if (rate == 1f && !_rateChanged) return;
            if (!_player.canSetPlaybackSpeed) throw new InvalidOperationException("The replay video cannot change rate.");
            if (!_rateChanged)
            {
                _beforeRate = _player.playbackSpeed;
                _beforeSkip = _player.skipOnDrop;
                _rateChanged = true;
            }
            _player.playbackSpeed = rate;
            if (_player.canSetSkipOnDrop) _player.skipOnDrop = rate > 1f || _beforeSkip;
            if (Math.Abs(_player.playbackSpeed - rate) > .001f)
                throw new InvalidOperationException("The replay video declined the requested rate.");
        }

        internal bool MatchesReplayTime(double expected, double duration)
        {
            if (!TryReadReplayPhase(out double actual, out _) || duration <= 0d || Failure != null) return false;
            double distance = Math.Abs(actual - expected % duration) % duration;
            double margin = _player.frameRate > 0 ? Math.Max(.095, 3d / _player.frameRate) : .1;
            return Math.Min(distance, duration - distance) <= margin;
        }

        internal void ResetReplayRate()
        {
            if (!_rateChanged) return;
            _rateChanged = false;
            try
            {
                if (_player == null || !_player.isPrepared) return;
                _player.playbackSpeed = _beforeRate;
                if (_player.canSetSkipOnDrop) _player.skipOnDrop = _beforeSkip;
            }
            catch (Exception error)
            {
                ChartExtMod.Log.Warning("[Replay] Could not release video playback rate: " + error.Message);
            }
        }

        internal void PauseForReplay()
        {
            if (_player != null && _player.isPrepared)
                _player.Pause();
        }

        internal bool QueueReplaySeek(double sourceSeconds)
        {
            if (_player == null || !_player.isPrepared)
                return false;
            if (!_player.canSetTime)
                throw new InvalidOperationException("This replay background cannot be positioned.");
            if (_replaySeekActive)
                throw new InvalidOperationException("A replay background position is already pending.");
            _replaySeekActive = true;
            _player.Pause();
            _playRequested = true;
            double expected = sourceSeconds;
            double tolerance = _player.frameRate > 0f ? 1d / _player.frameRate + .001d : .05d;
            if (_player.frame >= 0 && _player.texture != null && Math.Abs(_player.time - expected) <= tolerance)
            {
                _seekSeen = _targetFrameReady = true;
                return true;
            }
            _oldFrameEvents = _player.sendFrameReadyEvents;
            _seekCompleted = DelegateSupport.ConvertDelegate<VideoPlayer.EventHandler>(
                new Action<VideoPlayer>(video => { if (video.Pointer == _player?.Pointer) _seekSeen = true; }));
            _frameReady = DelegateSupport.ConvertDelegate<VideoPlayer.FrameReadyEventHandler>(
                new Action<VideoPlayer, long>((video, frame) =>
                {
                    if (!_seekSeen || video.Pointer != _player?.Pointer || frame < 0 ||
                        video.texture == null || Math.Abs(video.time - expected) > tolerance)
                        return;
                    _targetFrameReady = true;
                }));
            _player.add_seekCompleted(_seekCompleted);
            _player.add_frameReady(_frameReady);
            _player.sendFrameReadyEvents = true;
            _player.time = expected;
            return true;
        }

        internal bool ReplayFrameReady => _replaySeekActive && _targetFrameReady;

        internal void ClearReplaySeek(bool play)
        {
            var player = _player;
            if (player != null)
            {
                if (_seekCompleted != null) player.remove_seekCompleted(_seekCompleted);
                if (_frameReady != null)
                {
                    player.remove_frameReady(_frameReady);
                    player.sendFrameReadyEvents = _oldFrameEvents;
                }
                if (play) player.Play();
            }
            _seekCompleted = null;
            _frameReady = null;
            _seekSeen = _targetFrameReady = _replaySeekActive = false;
        }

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
            try { ClearReplaySeek(play: false); } catch { }
            ResetReplayRate();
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
