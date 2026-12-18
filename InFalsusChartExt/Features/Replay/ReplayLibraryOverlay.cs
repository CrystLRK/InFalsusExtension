using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
#if MELONLOADER
using Il2Cppifapp.Game.Scenes;
#elif BEPINEX
using ifapp.Game.Scenes;
#endif

namespace InFalsusChartExt
{
    // The launcher owns the selected chart and validates its selection again at
    // start. A false result leaves the cursor with the caller for disposal.
    internal interface IReplayWatchLauncher
    {
        bool TryPrepare(out ReplayWatchTarget target, out string error);
        bool TryStart(ReplayWatchTarget target, ReplayPlayback<ReplayConsumedInput> playback, out string error);
    }

    internal sealed class ReplayWatchTarget
    {
        private readonly byte[] _parameters;

        internal ReplayWatchTarget(ReplayFileIdentity identity, ReadOnlySpan<byte> gameplayParameters, object selection,
            Func<ReplayPlayback<ReplayConsumedInput>, string> getUnsupportedReason = null)
        {
            Identity = identity;
            _parameters = gameplayParameters.ToArray();
            Selection = selection ?? throw new ArgumentNullException(nameof(selection));
            GetUnsupportedReason = getUnsupportedReason;
        }

        internal ReplayFileIdentity Identity { get; }
        internal ReadOnlySpan<byte> GameplayParameters => _parameters;
        internal object Selection { get; }
        // Value-only inspection runs alongside playback decoding on the file worker.
        internal Func<ReplayPlayback<ReplayConsumedInput>, string> GetUnsupportedReason { get; }
    }

    internal static class ReplayLibraryOverlay
    {
        private const int PageSize = 6;
        private const int MaxPathLength = 512;

        private sealed class WorkResult(ReplayLibrary.Entry[] entries, string message,
            ReplayPlayback<ReplayConsumedInput> playback = null, ReplayRecordedGame recorded = null)
        {
            internal readonly ReplayLibrary.Entry[] Entries = entries;
            internal readonly string Message = message;
            internal readonly ReplayPlayback<ReplayConsumedInput> Playback = playback;
            internal readonly ReplayRecordedGame Recorded = recorded;
        }

        private sealed class WatchRequest(IReplayWatchLauncher launcher, ReplayWatchTarget target)
        {
#if LAYER_CANVAS
            internal readonly IntPtr Save = ReplayNativeWatch.WatchSave;
#endif
            internal readonly IReplayWatchLauncher Launcher = launcher;
            internal readonly ReplayWatchTarget Target = target;
        }

        private static IReplayWatchLauncher _launcher;
        private static WatchRequest _watch;
        private static Task<WorkResult> _pending;
        private static ReplayLibrary.Entry[] _entries = Array.Empty<ReplayLibrary.Entry>();
        private static int _page;
        private static string _path = string.Empty;
        private static string _message = string.Empty;
        private static LibraryView _view;
        private static CustomRatingView _rating;
        private static ReplayInputLease _inputLease;
        private static bool _pathFocused;
        private static bool _replacePath;
        private static int _clickFrame = -1;

        private static bool IsOpen { get; set; }
        internal static bool OwnsClick => IsOpen || _inputLease != null || _clickFrame == Time.frameCount;
        internal static bool CanOpen => GameScene.IfceRef0034 == null;

        internal static void BindLauncher(IReplayWatchLauncher launcher)
        {
            ArgumentNullException.ThrowIfNull(launcher);
            if (!ReferenceEquals(_launcher, launcher))
                _watch = null;
            _launcher = launcher;
        }

        internal static void UnbindLauncher(IReplayWatchLauncher launcher)
        {
            if (!ReferenceEquals(_launcher, launcher))
                return;
            _watch = null;
            _launcher = null;
        }

        internal static void Open() => OpenModal(false);

        internal static void OpenRating()
        {
            if (OptionsOverlay.CustomRatingEnabled) OpenModal(true);
        }

        private static void OpenModal(bool rating)
        {
            if (OwnsClick || !CanOpen || !Application.isFocused)
                return;
            _clickFrame = Time.frameCount;
            try
            {
                if (!TakeInput())
                {
                    ChartExtMod.Log.Warning("[Replay] the gameplay settings page did not grant input control.");
                    return;
                }
                if (rating)
                {
                    _rating = new CustomRatingView();
                    IsOpen = true;
                    return;
                }
                _view = new LibraryView();
                IsOpen = true;
                if (_pending == null)
                    Refresh();
            }
            catch (Exception error)
            {
                ChartExtMod.Log.Warning("[Replay] open library: " + error);
                Close();
            }
        }

        private static void Close(bool letMouseRelease = false)
        {
            IsOpen = false;
            LibraryMouse.DiscardClick();
            _watch = null;
            _path = string.Empty;
            FocusPath(false);
            var view = _view;
            _view = null;
            var rating = _rating;
            _rating = null;
            try { rating?.Dispose(); view?.Dispose(); }
            finally
            {
                if (!letMouseRelease)
                    ReleaseInput();
            }
        }

        private static bool TakeInput()
        {
            _inputLease = ReplayInputLease.TakeForLibrary(AutoplaySettingsOverlay.ReplayLibraryInputSource);
            if (_inputLease == null)
                return false;
            LibraryMouse.Start();
            return true;
        }

        private static void ReleaseInput()
        {
            var lease = _inputLease;
            _inputLease = null;
            try { LibraryMouse.Stop(); }
            finally { lease?.Dispose(); }
        }

        internal static void LateTick()
        {
            if (IsOpen || _inputLease == null)
                return;
            try
            {
                LibraryMouse.CheckDevice();
                if (Application.isFocused && _inputLease.IsCurrent && LibraryMouse.InFlight)
                    return;
            }
            catch (Exception error)
            {
                ChartExtMod.Log.Warning("[Replay] release library input: " + error);
            }
            ReleaseInput();
        }

        internal static void OnApplicationFocus(bool focus)
        {
            if (!focus && OwnsClick)
                Close();
        }

        internal static void Shutdown()
        {
            Close();
            var pending = _pending;
            _pending = null;
            if (pending != null)
                _ = pending.ContinueWith(DisposeAbandonedWork, CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }

        private static void DisposeAbandonedWork(Task<WorkResult> task)
        {
            if (task.IsCompletedSuccessfully)
                task.Result.Playback?.Dispose();
            else if (task.IsFaulted)
                _ = task.Exception;
        }

        internal static void Tick(bool optionsVisible)
        {
            if (IsOpen && (!optionsVisible || !CanOpen || !Application.isFocused || _inputLease?.IsCurrent != true))
                Close();
            try
            {
                if (IsOpen)
                {
                    LibraryMouse.CheckDevice();
                    if (_rating != null)
                    {
                        _rating.CheckLibrary();
                        if (TryClick(out var click) && _rating.BackRequested(click))
                            Close(letMouseRelease: true);
                        else if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                            Close();
                        return;
                    }
                    if (TryClick(out var point))
                        HandleClick(point);
                }
                CompleteWork();
                if (!IsOpen)
                    return;
                UpdateKeyboard();
                _view.Refresh(_entries, _page, LastPage, _path, _pathFocused, _replacePath,
                    _pending != null, _message);
            }
            catch (Exception error)
            {
                ChartExtMod.Log.Warning("[Replay] library UI: " + error);
                Close();
            }
        }

        private static void CompleteWork()
        {
            var completed = _pending;
            if (completed == null || !completed.IsCompleted)
                return;
            if (IsOpen && _watch != null && LibraryMouse.InFlight)
                return;

            var watch = _watch;
            _pending = null;
            _watch = null;
            ReplayPlayback<ReplayConsumedInput> playback = null;
            try
            {
                var result = completed.GetAwaiter().GetResult();
                playback = result.Playback;
                if (result.Entries != null)
                {
                    _entries = result.Entries;
                    _page = Math.Min(_page, LastPage);
                }
                _message = result.Message;
#if LAYER_CANVAS
                if (watch != null && IsOpen && (result.Recorded != null || playback != null) &&
                    (watch.Save == IntPtr.Zero || watch.Save != ReplayNativeWatch.WatchSave))
                {
                    _message = "存档已切换，已取消观看。";
                    return;
                }
                if (watch != null && IsOpen && (result.Recorded != null || playback != null) &&
                    !ReplayNativeWatch.CanWatch(out var reason))
                {
                    _message = result.Entries == null ? reason : _message + " " + reason;
                    return;
                }
#endif
                if (result.Recorded != null && IsOpen && watch != null && ReferenceEquals(watch.Launcher, _launcher))
                {
                    ReleaseInput();
                    if (ReplayNativeWatch.TryStartFromLibrary(result.Recorded, out string detail))
                        Close();
                    else
                        RestoreInput(detail);
                    return;
                }
                if (playback == null || !IsOpen || watch == null || !ReferenceEquals(watch.Launcher, _launcher))
                    return;

                ReleaseInput();
                if (!watch.Launcher.TryStart(watch.Target, playback, out string error))
                {
                    RestoreInput(error);
                    return;
                }

                playback = null;
                Close();
            }
            catch (Exception error)
            {
                _message = watch == null ? "无法处理回放文件。" : "无法启动独立回放。";
                ChartExtMod.Log.Warning("[Replay] " + error.Message);
                if (IsOpen && _inputLease == null)
                    RestoreInput(_message);
            }
            finally
            {
                playback?.Dispose();
            }
        }

        private static void RestoreInput(string detail)
        {
            _message = detail ?? "当前无法开始观看，请重新选择谱面。";
            try
            {
                if (Application.isFocused && TakeInput())
                    return;
            }
            catch (Exception error) { ChartExtMod.Log.Warning("[Replay] restore library input: " + error); }
            Close();
        }

        private static int LastPage => Math.Max(0, (_entries.Length - 1) / PageSize);

        private static void Refresh()
        {
            string directory = ReplayLibrary.DirectoryPath;
            _pending = Task.Run(() => new WorkResult(ReplayLibrary.List(directory), string.Empty));
        }

        private static void Import()
        {
            string directory = ReplayLibrary.DirectoryPath;
            string path = _path;
            _watch = new WatchRequest(_launcher, null);
            _pending = Task.Run(() =>
            {
                var status = ReplayLibrary.Import(path, directory, out string archived);
                if (status != ReplayReadStatus.Success)
                    return new WorkResult(null, ReplayLibrary.Explain(status));
                ReplayFile.ReadVersionTwo(archived, out var recorded);
                try
                {
                    return new WorkResult(ReplayLibrary.List(directory), "已导入本地回放。", recorded: recorded);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    return new WorkResult(null, "已导入回放，列表暂时无法刷新。", recorded: recorded);
                }
            });
        }

        private static void Watch(string path)
        {
#if LAYER_CANVAS
            if (!ReplayNativeWatch.CanWatch(out var reason)) { _message = reason; return; }
#endif
            var launcher = _launcher;
            if (launcher == null)
            {
                _message = "独立播放尚未就绪。";
                return;
            }
            launcher.TryPrepare(out var target, out string detail);
            _watch = new WatchRequest(launcher, target);
            _pending = Task.Run(() =>
            {
                var versionTwo = ReplayFile.ReadVersionTwo(path, out var recorded);
                if (versionTwo == ReplayReadStatus.Success)
                    return new WorkResult(null, string.Empty, recorded: recorded);
                if (versionTwo != ReplayReadStatus.UnsupportedVersion)
                    return new WorkResult(null, ReplayLibrary.Explain(versionTwo));
                if (target == null)
                    return new WorkResult(null, detail ?? "请先在选曲页选定旧版回放对应的谱面和难度。");
                var status = ReplayPlayback<ReplayConsumedInput>.Open(path, target.Identity, target.GameplayParameters,
                    ReplayConsumedInputCodec.Instance, out var playback);
                if (status != ReplayReadStatus.Success)
                    return new WorkResult(null, ReplayLibrary.Explain(status));
                try
                {
                    string reason = target.GetUnsupportedReason?.Invoke(playback);
                    if (reason != null)
                    {
                        playback.Dispose();
                        return new WorkResult(null, reason);
                    }
                    return new WorkResult(null, string.Empty, playback);
                }
                catch
                {
                    playback.Dispose();
                    throw;
                }
            });
        }

        private static bool TryClick(out Vector2 point)
        {
            point = default;
#if LAYER_CANVAS
            if (_inputLease?.IsCurrent != true)
            {
                LibraryMouse.DiscardClick();
                return false;
            }
#endif
            if (_clickFrame == Time.frameCount || !LibraryMouse.TryTakeClick(out point))
                return false;
            _clickFrame = Time.frameCount;
            return true;
        }

        private static class LibraryMouse
        {
            private readonly record struct Click(Vector2 Position, int DeviceId, int Frame);

            private static Il2CppSystem.Action<InputEventPtr, InputDevice> _listener;
            private static bool _registered;
            private static bool _active;
            private static int _openedFrame;
            private static Click? _pending;
            private static int? _heldDevice;
            private static int _lastEdgeFrame = -1;
            private static Exception _failure;

            internal static bool InFlight => _heldDevice.HasValue || _lastEdgeFrame == Time.frameCount;

            internal static void Start()
            {
                _listener ??= DelegateSupport.ConvertDelegate<Il2CppSystem.Action<InputEventPtr, InputDevice>>(
                    new Action<InputEventPtr, InputDevice>(OnInputEvent));
                if (!_registered)
                {
                    InputSystem.onEvent += _listener;
                    _registered = true;
                }
                _openedFrame = Time.frameCount;
                _active = true;
            }

            private static void OnInputEvent(InputEventPtr inputEvent, InputDevice device)
            {
                if (!_active)
                    return;
                try
                {
                    if (!Application.isFocused || device == null || !inputEvent.valid ||
                        (!inputEvent.IsA<StateEvent>() && !inputEvent.IsA<DeltaStateEvent>()))
                        return;
                    var mouse = device.TryCast<Mouse>();
                    if (mouse == null)
                        return;
                    int deviceId = mouse.deviceId;
                    if (_heldDevice is int held && held != deviceId)
                        return;

                    // onEvent sees the state before this event has been applied. A
                    // mouse delta without the button field cannot end the gesture.
                    var button = mouse.leftButton;
                    if (!button.ReadValueFromEvent(inputEvent, out float value) || !float.IsFinite(value))
                        return;
                    bool pressed = button.IsValueConsideredPressed(value);
                    if (pressed == button.isPressed)
                        return;

                    int frame = Time.frameCount;
                    if (!pressed)
                    {
                        if (_heldDevice == deviceId)
                        {
                            _heldDevice = null;
                            _lastEdgeFrame = frame;
                        }
                        return;
                    }
                    if (!IsOpen)
                        return;
#if LAYER_CANVAS
                    if (_inputLease?.IsCurrent != true) return;
#endif

                    _heldDevice = deviceId;
                    _lastEdgeFrame = frame;
                    if (frame == _openedFrame || frame == _clickFrame)
                        return;
                    if (_pending is Click pending && frame - pending.Frame <= 1)
                        return;

                    var position = mouse.position;
                    if (!position.ReadValueFromEvent(inputEvent, out Vector2 point))
                        point = position.ReadValue();
                    if (float.IsFinite(point.x) && float.IsFinite(point.y))
                        _pending = new Click(point, deviceId, frame);
                }
                catch (Exception error)
                {
                    _active = false;
                    _failure = error;
                }
            }

            internal static void CheckDevice()
            {
                if (_failure != null)
                    throw new InvalidOperationException("The replay library mouse listener failed.", _failure);
                if (_heldDevice is int held && InputSystem.GetDeviceById(held) == null)
                {
                    _heldDevice = null;
                    _lastEdgeFrame = -1;
                }
                if (_pending is Click click && (Time.frameCount - click.Frame > 1 ||
                    InputSystem.GetDeviceById(click.DeviceId) == null))
                    DiscardClick();
            }

            internal static bool TryTakeClick(out Vector2 point)
            {
                point = default;
                if (_pending is not Click click)
                    return false;
                DiscardClick();
                point = click.Position;
                return true;
            }

            internal static void DiscardClick() => _pending = null;

            internal static void Stop()
            {
                _active = false;
                DiscardClick();
                _heldDevice = null;
                _lastEdgeFrame = -1;
                _failure = null;
                if (!_registered)
                    return;
                try
                {
                    InputSystem.onEvent -= _listener;
                    _registered = false;
                }
                catch (Exception error)
                {
                    // Keep the registration identity if the remove failed.
                    ChartExtMod.Log.Warning("[Replay] remove library mouse listener: " + error);
                }
            }
        }

        private static void HandleClick(Vector2 point)
        {
            if (RuntimeCanvasUi.Contains(_view.Back, point))
            {
                Close(letMouseRelease: true);
                return;
            }
            FocusPath(RuntimeCanvasUi.Contains(_view.Path, point));
            if (_pending != null)
                return;

            if (RuntimeCanvasUi.Contains(_view.Paste, point))
                SetPath(GUIUtility.systemCopyBuffer);
            else if (RuntimeCanvasUi.Contains(_view.Import, point))
                Import();
            else if (RuntimeCanvasUi.Contains(_view.Reload, point))
                Refresh();
            else if (_page > 0 && RuntimeCanvasUi.Contains(_view.Previous, point))
                _page--;
            else if (_page < LastPage && RuntimeCanvasUi.Contains(_view.Next, point))
                _page++;
            else
            {
                for (int i = 0; i < PageSize; i++)
                {
                    int index = _page * PageSize + i;
                    if (index >= _entries.Length)
                        break;
                    if (!RuntimeCanvasUi.Contains(_view.Watch[i], point))
                        continue;
                    Watch(_entries[index].Path);
                    return;
                }
            }
        }

        private static void FocusPath(bool focused)
        {
            _pathFocused = focused;
            if (!focused)
                _replacePath = false;
        }

        private static void UpdateKeyboard()
        {
            if (!_pathFocused || !Application.isFocused)
            {
                FocusPath(false);
                return;
            }
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (keyboard.escapeKey.wasPressedThisFrame)
                FocusPath(false);
            else if (keyboard.ctrlKey.isPressed && keyboard.aKey.wasPressedThisFrame)
                _replacePath = true;
            else if (keyboard.ctrlKey.isPressed && keyboard.vKey.wasPressedThisFrame)
                SetPath(GUIUtility.systemCopyBuffer);
            else if (keyboard.backspaceKey.wasPressedThisFrame && _path.Length > 0)
            {
                int last = _path.Length - 1;
                if (last > 0 && char.IsSurrogatePair(_path[last - 1], _path[last]))
                    last--;
                SetPath(_replacePath ? string.Empty : _path[..last]);
            }
        }

        // The actual IL2CPP loader cannot bridge Action<char>. Read the
        // same Unity event stream used for Autoplay clicks without drawing IMGUI.
        internal static void ReadPathTextEvent()
        {
#if LAYER_CANVAS
            if (!IsOpen || !_pathFocused || _inputLease?.IsCurrent != true) return;
#endif
            if (!IsOpen || !_pathFocused || !AutoplaySettingsOverlay.Visible || !Application.isFocused)
                return;
            var current = Event.current;
            if (current == null || current.type != EventType.KeyDown || current.command ||
                (current.control && !current.alt))
                return;
            char character = current.character;
            if (char.IsControl(character))
                return;
            if (_replacePath)
                SetPath(string.Empty);
            if (_path.Length < MaxPathLength)
                _path += character;
            current.Use();
        }

        private static void SetPath(string value)
        {
            value ??= string.Empty;
            int length = Math.Min(value.Length, MaxPathLength);
            if (length < value.Length && char.IsSurrogatePair(value[length - 1], value[length]))
                length--;
            _path = value[..length];
            _replacePath = false;
        }

        private sealed class LibraryView : IDisposable
        {
            internal readonly RuntimeCanvasUi.CanvasButton Back, Path, Paste, Import, Reload, Previous, Next;
            internal readonly RuntimeCanvasUi.CanvasButton[] Watch = new RuntimeCanvasUi.CanvasButton[PageSize];
            private readonly GameObject _root;
            private readonly Text[] _names = new Text[PageSize];
            private readonly Text _status, _pageLabel, _empty;
            private ReplayLibrary.Entry[] _lastEntries;
            private int _lastPage = -1;
            private bool? _lastBusy;
            private string _lastPath, _lastStatus;
            private bool _lastFocused, _lastReplace;

            internal LibraryView()
            {
                _root = RuntimeCanvasUi.CreateCanvas("IFCE_ReplayLibrary", short.MaxValue).gameObject;
                try
                {
                    var shade = RuntimeCanvasUi.CreateFullScreenPanel(_root.transform, new Color(0, 0, 0, .64f));
                    var center = new Vector2(.5f, .5f);
                    var panel = RuntimeCanvasUi.CreatePanel(shade, new Vector2(690, 540), Vector2.zero,
                        new Color(0, 0, 0, .84f), center, center);
                    Text Line(string text, float y, float width = 654, int font = 16) =>
                        RuntimeCanvasUi.CreateText(panel, text, font, new Vector2(width, 32), new Vector2(18, -y));
                    RuntimeCanvasUi.CanvasButton Button(string text, float x, float y, float width) =>
                        RuntimeCanvasUi.CreateButton(panel, text, new Vector2(width, 34), new Vector2(x, -y), null);

                    Line("本地回放", 12, 520, 18);
                    Back = Button("返回", 582, 12, 90);
                    Line("输入本地 .replay 文件的完整路径", 52);
                    Path = Button("", 18, 86, 466);
                    Path.Label.alignment = TextAnchor.MiddleLeft;
                    Path.Label.horizontalOverflow = HorizontalWrapMode.Overflow;
                    var mask = Path.Rect.gameObject.AddComponent<RectMask2D>();
                    mask.padding = new Vector4(8f, 0f, 8f, 0f);
                    Path.Label.rectTransform.offsetMin = new Vector2(8f, 0f);
                    Path.Label.rectTransform.offsetMax = new Vector2(-8f, 0f);
                    Paste = Button("粘贴", 492, 86, 84);
                    Import = Button("导入", 584, 86, 88);
                    Reload = Button("刷新", 18, 128, 84);
                    _empty = Line("暂无本地回放。", 174);
                    for (int i = 0; i < PageSize; i++)
                    {
                        int y = 174 + 44 * i;
                        _names[i] = Line("", y, 550);
                        Watch[i] = Button("观看", 584, y, 88);
                    }
                    Previous = Button("上一页", 18, 442, 84);
                    Next = Button("下一页", 110, 442, 84);
                    _pageLabel = RuntimeCanvasUi.CreateText(panel, "", 16, new Vector2(200, 34), new Vector2(208, -442));
                    _status = Line("", 490);
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            internal void Refresh(ReplayLibrary.Entry[] entries, int page, int lastPage, string path, bool focused,
                bool replace, bool busy, string message)
            {
                if (_lastEntries != entries || _lastPage != page || _lastBusy != busy)
                {
                    _empty.gameObject.SetActive(entries.Length == 0);
                    for (int i = 0; i < PageSize; i++)
                    {
                        int index = page * PageSize + i;
                        bool hasEntry = index < entries.Length;
                        _names[i].gameObject.SetActive(hasEntry);
                        Watch[i].Rect.gameObject.SetActive(hasEntry);
                        if (hasEntry)
                        {
                            RuntimeCanvasUi.SetLabel(_names[i], entries[index].Name);
                            SetAvailable(Watch[i], !busy);
                        }
                    }
                    _pageLabel.text = $"{page + 1} / {lastPage + 1}";
                    SetAvailable(Previous, !busy && page > 0);
                    SetAvailable(Next, !busy && page < lastPage);
                    SetAvailable(Paste, !busy);
                    SetAvailable(Import, !busy);
                    SetAvailable(Reload, !busy);
                    _lastEntries = entries;
                    _lastPage = page;
                    _lastBusy = busy;
                }
                if (_lastPath != path || _lastFocused != focused || _lastReplace != replace)
                {
                    Path.Label.alignment = focused && path.Length > 45 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                    Path.Label.color = replace ? new Color(.64f, .82f, 1f) : Color.white;
                    RuntimeCanvasUi.SetLabel(Path.Label, focused ? path + "|" : path);
                    _lastPath = path;
                    _lastFocused = focused;
                    _lastReplace = replace;
                }
                string status = busy ? "正在处理回放…" : message;
                if (_lastStatus != status)
                {
                    RuntimeCanvasUi.SetLabel(_status, status);
                    _lastStatus = status;
                }
            }

            private static void SetAvailable(RuntimeCanvasUi.CanvasButton button, bool available) =>
                button.Label.color = available ? Color.white : new Color(1f, 1f, 1f, .4f);

            public void Dispose()
            {
                _root.SetActive(false);
                UnityEngine.Object.Destroy(_root);
            }
        }
    }
}
