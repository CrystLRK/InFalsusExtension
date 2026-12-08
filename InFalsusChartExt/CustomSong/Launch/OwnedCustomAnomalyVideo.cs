using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Audio;
using InFalsusChartExt.CustomSong.Lifecycle;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
#if MELONLOADER
using Il2Cpp_J;
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using _J;
using ifapp.Game.Input;
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    /// <summary>Plays one local intro before the already-owned custom source submits gameplay.</summary>
    internal sealed class OwnedCustomAnomalyVideo
    {
        internal enum End { Pending, Continue, Cancel, Failed }

        private const double InputWaitSeconds = 2.0, PrepareSeconds = 8.0, ProgressSeconds = 8.0;
        private readonly InputReceiver _source;
        private readonly string _path;
        private readonly Func<bool> _targetMatches;
        private readonly bool _results;
        internal readonly CustomChartLaunchRequest Request;
        internal readonly Action<bool> Resume;
        private GameObject _object;
        private VideoPlayer _player;
        private GameObject _display;
        private RawImage _surface;
        private AspectRatioFitter _aspect;
        private GameObject _banner;
        private RuntimeCanvasUi.CanvasButton _skip, _cancel;
        private VideoPlayer.EventHandler _finished;
        private VideoPlayer.ErrorEventHandler _error;
        private IDisposable _lease;
        private _Cg _audioController;
        private (IntPtr channel, IntPtr sound) _audioHandles;
        private bool _inputOwned, _playing, _audioPaused;
        private long _lastFrame = -1;
        private double _deadline;
        private double _bannerEnd;
        private int _signal;
        internal string Problem { get; private set; }
        internal bool OwnsInput => _inputOwned;
        internal bool HasPreparedVideo => _playing || _bannerEnd != 0;

        internal OwnedCustomAnomalyVideo(InputReceiver source, CustomChartLaunchRequest request, string path,
            Func<bool> targetMatches, Action<bool> resume, CustomLibraryGeneration generation, bool results)
        {
            _source = source; Request = request; _path = path; _targetMatches = targetMatches;
            Resume = resume; _results = results;
            _deadline = Time.realtimeSinceStartupAsDouble + InputWaitSeconds;
            _lease = generation.Acquire();
        }

        internal bool IsCurrent => IsBeforeSubmit(Request.Phase) && Request.LibraryGeneration == CustomSongRuntime.ValidatedGeneration &&
            Request.SourceIsCurrent() && _source.gameObject.activeInHierarchy && _targetMatches();

        internal static bool IsBeforeSubmit(CustomChartLaunchPhase phase) =>
            phase == CustomChartLaunchPhase.Instantiated || phase == CustomChartLaunchPhase.Confirming;

        internal static bool CanResume(End end, bool current, bool ownsInput) =>
            current && ownsInput && (end == End.Continue || end == End.Failed);

        internal End Tick()
        {
            try
            {
                if (!IsCurrent) return End.Cancel;
                if (_inputOwned && !OwnedCustomLibraryMenuFlow.InputHeadIs(_source)) return End.Cancel;
                End signal = (End)Volatile.Read(ref _signal);
                if (signal != End.Pending) return signal;

                double now = Time.realtimeSinceStartupAsDouble;
                if (_player == null)
                {
                    if (!OwnedCustomLibraryMenuFlow.InputHeadIs(_source) || _source.DisableInputEvents != _results)
                        return now < _deadline ? End.Pending : End.Cancel;
                    if (!_results) _source.DisableInputEvents = true;
                    _inputOwned = true;
                    Prepare();
                    _deadline = now + PrepareSeconds;
                }
                else if (!_playing && _player.isPrepared)
                {
                    if (_bannerEnd == 0 && !_results)
                    {
                        _banner.SetActive(true);
                        _bannerEnd = now + OwnedCustomRehearsalSelection.BannerSeconds;
                        return End.Pending;
                    }
                    if (now < _bannerEnd) return End.Pending;
                    _banner.SetActive(false);
                    PauseSourceAudio();
                    _player.Play();
                    _playing = true;
                    _deadline = now + ProgressSeconds;
                }
                else if (_playing && !AudioIsCurrent())
                    return Fail("anomaly source audio changed during playback");
                else if (_playing && _player.frame > _lastFrame)
                {
                    _lastFrame = _player.frame;
                    if (_surface.texture == null && _player.texture is Texture frame && frame != null)
                    {
                        _surface.texture = frame;
                        _aspect.aspectRatio = (float)frame.width / Math.Max(1, frame.height);
                        _surface.enabled = true;
                    }
                    _deadline = now + ProgressSeconds;
                }
                else if (now >= _deadline)
                    return Fail(_playing ? "anomaly video stalled" : "anomaly video preparation timed out");
                return End.Pending;
            }
            catch (Exception error) { return Fail(error.Message); }
        }

        private void Prepare()
        {
            if (!File.Exists(_path)) throw new FileNotFoundException("anomaly video disappeared from its snapshot");
            _object = new GameObject("IFCE_CustomAnomalyVideo");
            SceneManager.MoveGameObjectToScene(_object, _source.gameObject.scene);
            _player = _object.AddComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.source = VideoSource.Url;
            _player.renderMode = VideoRenderMode.APIOnly;
            _player.audioOutputMode = VideoAudioOutputMode.Direct;
            _player.controlledAudioTrackCount = 1;
            _player.EnableAudioTrack(0, true);
            _player.isLooping = false;
            _player.url = new Uri(_path).AbsoluteUri;
            _finished = DelegateSupport.ConvertDelegate<VideoPlayer.EventHandler>(
                new Action<VideoPlayer>(player => { if (SamePlayer(player)) Signal(End.Continue); }));
            _error = DelegateSupport.ConvertDelegate<VideoPlayer.ErrorEventHandler>(
                new Action<VideoPlayer, string>((player, message) => { if (SamePlayer(player)) Signal(End.Failed); }));
            _player.add_loopPointReached(_finished);
            _player.add_errorReceived(_error);
            PrepareDisplay();
            _player.Prepare();
        }

        private void PrepareDisplay()
        {
            var canvas = RuntimeCanvasUi.CreateCanvas("IFCE Custom Anomaly Intro", short.MaxValue);
            _display = canvas.gameObject;
            var panel = RuntimeCanvasUi.CreateFullScreenPanel(canvas.transform, Color.black);
            var output = new GameObject("Video");
            _surface = output.AddComponent<RawImage>();
            var rect = _surface.rectTransform;
            rect.SetParent(panel, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _aspect = output.AddComponent<AspectRatioFitter>();
            _aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            _surface.enabled = false;
            _surface.raycastTarget = false;
            var banner = RuntimeCanvasUi.CreatePanel(panel, new Vector2(680f, 76f), new Vector2(0f, -36f),
                new Color(0.73f, 0.06f, 0.15f, 0.98f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            string title = InFalsusChartExt.CustomSong.Discovery.CustomSongSchema.Language(
                Request.Chart.Song.Titles, InFalsusChartExt.CustomSong.Discovery.CustomSongSchema.LanguageIndex(
                    (int)Il2CppStr.Strings.GetCurrentLocalization())) ?? Request.Chart.Song.Config.Id;
            RuntimeCanvasUi.CreateText(banner, title, 19, new Vector2(644f, 64f),
                new Vector2(18f, -6f), TextAnchor.MiddleCenter);
            _banner = banner.gameObject;
            _banner.SetActive(false);
            _skip = VideoButton(panel, "Skip", -238f, () => Signal(End.Continue));
            _cancel = VideoButton(panel, "Cancel", -119f, () => Signal(End.Cancel));
        }

        private static RuntimeCanvasUi.CanvasButton VideoButton(Transform panel, string title, float x, Action click)
        {
            var button = RuntimeCanvasUi.CreateButton(panel, title, new Vector2(108f, 39f), Vector2.zero, click);
            button.Rect.anchorMin = button.Rect.anchorMax = new Vector2(1f, 0f);
            button.Rect.anchoredPosition = new Vector2(x, 55f);
            return button;
        }

        private bool SamePlayer(VideoPlayer player) => player is not null && _player is not null && player.Pointer == _player.Pointer;
        private void Signal(End end) => Interlocked.CompareExchange(ref _signal, (int)end, (int)End.Pending);
        private End Fail(string problem) { Problem = problem; return End.Failed; }

        internal void OnGUI()
        {
            var current = Event.current;
            if (!_inputOwned || _display == null || Volatile.Read(ref _signal) != 0 ||
                current == null || current.type != EventType.MouseDown || current.button != 0) return;
            var point = new Vector2(current.mousePosition.x, Screen.height - current.mousePosition.y);
            if (HasPreparedVideo && RectTransformUtility.RectangleContainsScreenPoint(_skip.Rect, point))
                _skip.OnClick();
            else if (RectTransformUtility.RectangleContainsScreenPoint(_cancel.Rect, point))
                _cancel.OnClick();
            current.Use();
        }

        private _Cg SourceAudio() => _source is SongSelectScene select ? select._vr : ((ResultsScene)_source)._oq;

        private static (IntPtr channel, IntPtr sound) AudioHandles(_Cg controller) => controller is null || controller.Pointer == IntPtr.Zero
            ? (IntPtr.Zero, IntPtr.Zero)
            : (Marshal.ReadIntPtr(controller.Pointer, NativeLayoutCatalog.CustomSong.AudioChannel),
                Marshal.ReadIntPtr(controller.Pointer, NativeLayoutCatalog.CustomSong.AudioSound));

        private void PauseSourceAudio()
        {
            _audioController = SourceAudio();
            _audioHandles = AudioHandles(_audioController);
            var (channel, sound) = _audioHandles;
            if (channel == IntPtr.Zero || sound == IntPtr.Zero) return;
            if (FmodExports.IsPlaying(channel, out int playing) != 0)
                throw new InvalidOperationException("anomaly could not verify its source audio");
            if (playing == 0) return;
            if (FmodExports.GetPaused(channel, out int paused) != 0)
                throw new InvalidOperationException("anomaly could not read its source audio state");
            if (paused != 0) return;
            if (FmodExports.SetPaused(channel, true) != 0)
                throw new InvalidOperationException("anomaly could not pause its source audio");
            _audioPaused = true;
        }

        private bool AudioIsCurrent()
        {
            _Cg current = SourceAudio();
            return (current?.Pointer ?? IntPtr.Zero) == (_audioController?.Pointer ?? IntPtr.Zero) &&
                AudioHandles(current) == _audioHandles;
        }

        private bool SourceIdentityIsLive()
        {
            if (_source == null || _source.GetInstanceID() != Request.SourceInstanceId) return false;
            var scene = _source.gameObject.scene;
            return scene.handle == Request.SourceSceneHandle && scene.name == Request.SourceSceneName &&
                scene.IsValid() && scene.isLoaded;
        }

        internal void Release(bool continuing)
        {
            var player = _player; _player = null;
            var root = _object; _object = null;
            if (player != null)
            {
                Cleanup(() => { if (_finished != null) player.remove_loopPointReached(_finished); });
                Cleanup(() => { if (_error != null) player.remove_errorReceived(_error); });
                Cleanup(player.Stop);
            }
            _finished = null; _error = null;
            if (_display != null) Cleanup(() => UnityEngine.Object.Destroy(_display));
            _display = null; _surface = null; _aspect = null; _skip = null; _cancel = null;
            _banner = null;
            if (root != null) Cleanup(() => UnityEngine.Object.Destroy(root));
            Cleanup(() =>
            {
                if (!_audioPaused || !SourceIdentityIsLive() || !AudioIsCurrent()) return;
                if (FmodExports.SetPaused(_audioHandles.channel, false) != 0)
                    throw new InvalidOperationException("anomaly could not restore its source audio");
            });
            _audioPaused = false; _audioController = null;
            Cleanup(() =>
            {
                if ((_inputOwned || _results) && (!_results || !continuing) &&
                    SourceIdentityIsLive() && _source.DisableInputEvents)
                    _source.DisableInputEvents = false;
            });
            _inputOwned = false;
            Cleanup(() => _lease?.Dispose()); _lease = null;
        }

        private void Cleanup(Action release)
        {
            try { release(); }
            catch (Exception error) { Problem ??= error.Message; }
        }
    }
}
