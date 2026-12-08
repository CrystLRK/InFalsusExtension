using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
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

        private sealed class WorkResult(ReplayLibrary.Entry[] entries, string message,
            ReplayPlayback<ReplayConsumedInput> playback = null)
        {
            internal readonly ReplayLibrary.Entry[] Entries = entries;
            internal readonly string Message = message;
            internal readonly ReplayPlayback<ReplayConsumedInput> Playback = playback;
        }

        private sealed class WatchRequest(IReplayWatchLauncher launcher, ReplayWatchTarget target)
        {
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

        internal static bool IsOpen { get; private set; }
        internal static bool CanOpen => GameScene._xn == null;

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

        internal static void Open()
        {
            if (!CanOpen)
                return;
            IsOpen = true;
            if (_pending == null)
                Refresh();
        }

        internal static void Close()
        {
            IsOpen = false;
            _watch = null;
            _path = string.Empty;
        }

        internal static void Tick(bool optionsVisible)
        {
            if (IsOpen && (!optionsVisible || !CanOpen))
                Close();
            var completed = _pending;
            if (completed == null || !completed.IsCompleted)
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
                if (playback == null || !IsOpen || watch == null || !ReferenceEquals(watch.Launcher, _launcher))
                    return;

                if (!watch.Launcher.TryStart(watch.Target, playback, out string error))
                {
                    _message = error ?? "当前无法开始观看，请重新选择谱面。";
                    return;
                }

                playback = null;
                Close();
                OptionsOverlay.Close();
            }
            catch (Exception error)
            {
                _message = watch == null ? "无法处理回放文件。" : "无法启动独立回放。";
                ChartExtMod.Log.Warning("[Replay] " + error.Message);
            }
            finally
            {
                playback?.Dispose();
            }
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
            _pending = Task.Run(() =>
            {
                var status = ReplayLibrary.Import(path, directory, out _);
                if (status != ReplayReadStatus.Success)
                    return new WorkResult(null, ReplayLibrary.Explain(status));
                try
                {
                    return new WorkResult(ReplayLibrary.List(directory), "已导入本地回放。");
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    return new WorkResult(null, "已导入回放，列表暂时无法刷新。");
                }
            });
        }

        private static void Watch(string path)
        {
            var launcher = _launcher;
            if (launcher == null)
            {
                _message = "独立播放尚未就绪。";
                return;
            }
            if (!launcher.TryPrepare(out var target, out string detail) || target == null)
            {
                _message = detail ?? "请先在选曲页选定对应谱面和难度。";
                return;
            }
            _watch = new WatchRequest(launcher, target);
            _pending = Task.Run(() =>
            {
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

        internal static void Draw()
        {
            const float width = 540f, height = 346f;
            var panel = new Rect(Math.Max(0f, (Screen.width - width) * .5f),
                Math.Max(0f, (Screen.height - height) * .5f), width, height);
            GUI.Box(panel, "本地回放");
            if (GUI.Button(At(panel, width - 58f, 5f, 50f), "返回"))
            {
                Close();
                return;
            }
            GUI.Label(At(panel, 12f, 29f, width - 24f), "输入本地 .replay 文件的完整路径");
            _path = GUI.TextField(At(panel, 12f, 54f, width - 178f), _path, 512);

            bool oldEnabled = GUI.enabled;
            try
            {
                GUI.enabled = oldEnabled && _pending == null;
                if (GUI.Button(At(panel, width - 158f, 54f, 64f), "粘贴"))
                    _path = GUIUtility.systemCopyBuffer ?? string.Empty;
                if (GUI.Button(At(panel, width - 86f, 54f, 74f), "导入") && _pending == null)
                    Import();
                if (GUI.Button(At(panel, 12f, 85f, 66f), "刷新") && _pending == null)
                    Refresh();
                if (_entries.Length == 0)
                    GUI.Label(At(panel, 12f, 119f, width - 24f), "暂无本地回放。");
                for (int i = 0; i < PageSize; i++)
                {
                    int index = _page * PageSize + i;
                    if (index >= _entries.Length)
                        break;

                    var entry = _entries[index];
                    float y = 116f + i * 27f;
                    GUI.Label(At(panel, 12f, y, width - 108f), entry.Name);
                    if (GUI.Button(At(panel, width - 86f, y, 74f), "观看") && _pending == null)
                        Watch(entry.Path);
                }
                if (GUI.Button(At(panel, 12f, 281f, 66f), "上一页") && _page > 0)
                    _page--;
                if (GUI.Button(At(panel, 82f, 281f, 66f), "下一页") && _page < LastPage)
                    _page++;
                GUI.Label(At(panel, 157f, 281f, width - 169f), $"{_page + 1} / {LastPage + 1}");
            }
            finally
            {
                GUI.enabled = oldEnabled;
            }
            GUI.Label(At(panel, 12f, 312f, width - 24f), _pending != null ? "正在处理回放…" : _message);
        }

        private static Rect At(Rect panel, float x, float y, float width) =>
            new Rect(panel.x + x, panel.y + y, width, 23f);
    }
}
