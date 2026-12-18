using System;
using System.Collections;
using System.IO;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Audio;
using InFalsusChartExt.CustomSong.Config;
using InFalsusChartExt.CustomSong.Install;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
#if LAYER_CANVAS
using UiSettingsLayer = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasSettingsLayer;
#else
using Il2Cppifapp.Game.UI.Settings;
#endif
#elif BEPINEX
using ifapp.Game.Input;
using ifapp.Game.Scenes;
#if LAYER_CANVAS
using UiSettingsLayer = ifapp.Game.UI.LayerCanvas.LayerCanvasSettingsLayer;
#else
using ifapp.Game.UI.Settings;
#endif
#endif
using UnityEngine;

namespace InFalsusChartExt
{
    internal enum CustomLibraryReloadPhase { Idle, Preparing, NativeCandidate, PublishCandidate, Leaving, Recovering, RestartRequired }

    /// <summary>One manual request; preparation stays reversible until the new pack menu owns input.</summary>
    internal static class CustomLibraryReloadCoordinator
    {
        private static long _nextRequest, _request;
        private static Component _source;
        private static SceneKey _sourceHandle;
        private static int _sourceInstance;
        private static UiSettingsLayer _settings;
        private static CustomLibraryGeneration _previous, _next;
        private static CustomLibraryPreparationJob _job;
        private static CustomLibraryPreparationJob _cancelingJob;
        private static CustomLibraryNativeCandidate _candidate;
        private static CustomLibraryPublishSnapshot _publication;
        private static OwnedCustomLibraryMenuFlow _menu;
        private static Exception _originalFailure;
        private static bool _admissionFailureLogged;
        private static string _message;
        private static double _showUntil;
        internal static CustomLibraryReloadPhase Phase { get; private set; }
        internal static bool IsBusy => Phase != CustomLibraryReloadPhase.Idle;
        internal static string Status { get; private set; } = "";
        internal static bool CanCancel => Phase is CustomLibraryReloadPhase.Preparing or
            CustomLibraryReloadPhase.NativeCandidate or CustomLibraryReloadPhase.PublishCandidate;

        internal static bool CanStart(out string reason)
        {
            try { return CheckStart(out reason); }
            catch (Exception error)
            {
                reason = "当前运行环境暂不支持完整重载，请重启后重试";
                if (!_admissionFailureLogged)
                {
                    _admissionFailureLogged = true;
                    ChartExtMod.Log.Warning("[CustomReload] Admission metadata is unavailable: " + error.Message);
                }
                return false;
            }
        }

        private static bool CheckStart(out string reason)
        {
            if (IsBusy) { reason = "正在重载或等待恢复，请勿重复操作"; return false; }
            if (_cancelingJob?.IsDisposalComplete == false)
            { reason = "正在清理已取消的准备任务，请稍候"; return false; }
            if (CustomLibraryInputSnapshot.HasUnreleasedRetirement)
            { reason = "上一份曲库缓存仍在清理或被占用，请稍候"; return false; }
            if (!CustomSongRuntime.IsInstalled || SongLibraryInstaller.OfficialBaseline == null ||
                !CustomSongRuntime.Generations.CanPrepare)
            {
                reason = string.IsNullOrEmpty(CustomLibraryStartupJob.ReloadUnavailableReason)
                    ? "本次启动尚未建立完整可恢复曲库，或旧资源仍在使用"
                    : CustomLibraryStartupJob.ReloadUnavailableReason;
                return false;
            }
            if (!NoGameplay()) { reason = "请先退出游玩、剧情或其它切换流程"; return false; }
            if (!LinkPlayReloadAdmission.Check(out _, out reason)) return false;
#if LAYER_CANVAS
            if (CoreScene.IfceRef0403 == null || CoreScene.IfceRef0404)
#else
            if (CoreScene.IfceRef0084 == null || CoreScene.IfceRef0184)
#endif
            { reason = "其它界面正在切换"; return false; }
#if LAYER_CANVAS
            var settings = LayerSettingsInput.Current;
            if (!LayerSettingsInput.Visible(settings)) { reason = "请在游玩设置中重载"; return false; }
#else
            UiSettingsLayer settings = CoreScene.IfceRef0084.uiSettingsLayer;
#endif
            if (settings == null || !settings.gameObject.activeInHierarchy || FindSource(settings) == null)
            { reason = "请从角色主页、曲包／选曲页或 LinkPlay 等待房间进入设置"; return false; }
            reason = ""; return true;
        }

        internal static void Start()
        {
            if (!CanStart(out string reason)) { Status = reason; return; }
            try
            {
#if LAYER_CANVAS
                _settings = LayerSettingsInput.Current;
#else
                _settings = CoreScene.IfceRef0084.uiSettingsLayer;
#endif
                _source = FindSource(_settings);
                _sourceHandle = _source.gameObject.scene.IdentityKey(); _sourceInstance = _source.GetInstanceID();
                _request = checked(++_nextRequest); _previous = CustomSongRuntime.Generations.Active;
                var policy = new CustomCompilePolicy(SkyBlockPolicy.OverlapHitPadding,
                    SkyBlockPolicy.MergeAcrossAuthoredGroups, SkyBlockPolicy.EnableSharedBranchJudgement);
                _job = new CustomLibraryPreparationJob(CustomSongPaths.ChartsRoot,
                    Path.Combine(PluginEnvironment.SharedDataDirectory, "cache", "library"), policy, _previous.AccountedBytes);
                Phase = CustomLibraryReloadPhase.Preparing;
                Status = "正在读取并检查完整自制谱库，可取消";
            }
            catch (Exception error) { FailBeforeLeaving(error); }
        }


        internal static void Tick()
        {
            if (_cancelingJob?.IsDisposalComplete == true) _cancelingJob = null;
            if (Phase == CustomLibraryReloadPhase.Idle || Phase == CustomLibraryReloadPhase.RestartRequired) return;
            try
            {
                if (CanCancel && !PreparationSourceIsCurrent()) { Cancel(); return; }
                switch (Phase)
                {
                    case CustomLibraryReloadPhase.Preparing:
                        _job.Tick();
                        if (!_job.IsCompleted) return;
                        _next = _job.TakeCompleted(); _job.Dispose(); _job = null;
                        var data = SourceData(_source);
                        _candidate = new CustomLibraryNativeCandidate(data, SongLibraryInstaller.OfficialBaseline,
                            _previous.Library.Plan, _next.Library.Plan, _previous.AccountedBytes, _next.AccountedBytes);
                        Phase = CustomLibraryReloadPhase.NativeCandidate; Status = "正在分批准备曲目与曲包";
                        break;
                    case CustomLibraryReloadPhase.NativeCandidate:
                        if (!_candidate.Advance()) return;
                        var access = SourceData(_source);
                        _publication = new CustomLibraryPublishSnapshot(access, _previous, _next, _candidate);
                        Phase = CustomLibraryReloadPhase.PublishCandidate; Status = "正在准备完整恢复资料";
                        break;
                    case CustomLibraryReloadPhase.PublishCandidate:
                        if (!_publication.Advance()) return;
#if LAYER_CANVAS
                        if (!PreparationSourceIsCurrent() || !NoGameplay() || CoreScene.IfceRef0404)
#else
                        if (!PreparationSourceIsCurrent() || !NoGameplay() || CoreScene.IfceRef0184)
#endif
                            throw new InvalidOperationException("Reload source changed before leaving the old menu");
                        long request = _request;
                        _menu = new OwnedCustomLibraryMenuFlow(_source, _settings,
                            () => PublishAfterUnload(request), CleanupReady, Commit,
                            () => LinkPlayReloadAdmission.Check(out _, out _));
                        Phase = CustomLibraryReloadPhase.Leaving; Status = "正在刷新曲库并返回角色主页，请稍候";
                        break;
                    case CustomLibraryReloadPhase.Leaving:
                    case CustomLibraryReloadPhase.Recovering:
                        _menu.Tick();
                        if (_menu.Error != null)
                        {
                            if (_menu.Recovering) { RequireRestart(_menu.Error); return; }
                            BeginRecovery(_menu.Error);
                            Phase = CustomLibraryReloadPhase.Recovering; Status = "正在恢复上一份曲库";
                            return;
                        }
                        if (!_menu.Completed) return;
                        bool recovered = _menu.Recovering;
                        string message = recovered ? "重载失败，已恢复原曲库" :
                            $"自制谱已重载：{_next.Library.Plan.Packs.Count} 个曲包，已禁用 {_next.Library.Rejected} 个坏难度";
                        ChartExtMod.Log.Msg("[CustomReload] request=" + _request + (recovered ? " restored: " + _originalFailure : " committed"));
                        ReleaseCandidate(recovered); Phase = CustomLibraryReloadPhase.Idle;
                        if (recovered) Report(message);
                        else { Status = message; _message = null; _showUntil = 0; }
                        break;
                }
            }
            catch (Exception error)
            {
                if (_menu != null)
                {
                    if (_menu.Recovering) RequireRestart(error);
                    else
                    {
                        BeginRecovery(error);
                        Phase = CustomLibraryReloadPhase.Recovering; Status = "正在恢复上一份曲库";
                    }
                }
                else FailBeforeLeaving(error);
            }
        }

        private static IEnumerator PublishAfterUnload(long request)
        {
            if (_request != request || !ReferenceEquals(CustomSongRuntime.Generations.Active, _previous))
                throw new InvalidOperationException("Reload publication request changed");
            CustomSongAudioController.Reset();
            _publication.RetireOldRuntimeResources();
            // Unity Object.Destroy is delayed. Only create the next menu after
            // leaving that destruction boundary; readiness is checked separately.
            int frame = Time.frameCount;
            while (Time.frameCount <= frame) yield return null;
            _publication.Publish();
        }

        private static void Commit()
        {
            _publication.Commit();
        }
        internal static void Cancel()
        {
            if (!CanCancel) return;
            ReleaseCandidate(true); Phase = CustomLibraryReloadPhase.Idle; Status = "已取消重载，原曲库保持可用";
        }
        private static bool PreparationSourceIsCurrent() => _source != null &&
            _source.GetInstanceID() == _sourceInstance && _source.gameObject.scene.isLoaded &&
            _source.gameObject.scene.IdentityKey() == _sourceHandle && _settings != null &&
            _settings.gameObject.activeInHierarchy &&
#if LAYER_CANVAS
            LayerSettingsInput.Current?.Pointer == _settings.Pointer && LayerSettingsInput.Visible(_settings) &&
#endif
            LinkPlayReloadAdmission.Check(out _, out _) &&
            ReferenceEquals(CustomSongRuntime.Generations.Active, _previous);
        private static bool NoGameplay() => !CustomSongLaunchRoutes.HasReloadBlocker &&
            !StoryTransitionLaunchRuntime.HasReloadBlocker &&
            Il2Cppifapp.Game.Scenes.Game.Track.IfceRef0001 == null && !BackgroundSkin.HasAttachedNativeMaterial();
        private static bool CleanupReady() => NoGameplay() && !ChartRuntimeLifecycle.IsSceneCleanupPending;

        private static Component FindSource(UiSettingsLayer settings)
        {
            var input = InputManager.Instance;
            if (input?.inputOwnershipStack == null) return null;
            int head = input.inputOwnershipStackHead;
            if (head < 0 || head >= input.inputOwnershipStack.Length) return null;
            for (int i = head; i >= 0; i--)
            {
                InputReceiver owner = input.inputOwnershipStack[i]?.Owner;
#if LAYER_CANVAS
                if (owner == null || LayerSettingsInput.Shared(owner) || owner.Pointer == CoreScene.IfceRef0403.Pointer || owner.Pointer == settings.Pointer ||
#else
                if (owner == null || owner.Pointer == CoreScene.IfceRef0084.Pointer || owner.Pointer == settings.Pointer ||
#endif
                    owner.transform.IsChildOf(settings.transform)) continue;
                Component source = owner.TryCast<SongSelectScene>() ?? (Component)owner.TryCast<HubScene>();
                source ??= owner.GetComponentInParent(Il2CppType.Of<SongSelectScene>())?.TryCast<SongSelectScene>();
                source ??= owner.GetComponentInParent(Il2CppType.Of<HubScene>())?.TryCast<HubScene>();
                if (source == null && LinkPlayReloadAdmission.Check(out bool waitingRoom, out _) && waitingRoom)
                {
#if LAYER_CANVAS
                    source = owner.TryCast<TitleSceneV2>();
                    source ??= owner.GetComponentInParent(Il2CppType.Of<TitleSceneV2>())?.TryCast<TitleSceneV2>();
#else
                    source = owner.TryCast<TitleScene>();
                    source ??= owner.GetComponentInParent(Il2CppType.Of<TitleScene>())?.TryCast<TitleScene>();
#endif
                }
                return source != null && source.gameObject.scene.isLoaded ? source : null;
            }
            return null;
        }
        internal static Il2Cppifapp.Game.Data.DataAccess SourceData(Component source) =>
#if LAYER_CANVAS
            (source as SongSelectScene)?.dataAccess ?? (source as HubScene)?.dataAccess ?? (source as TitleSceneV2)?.dataAccess;
#else
            (source as SongSelectScene)?.dataAccess ?? (source as HubScene)?.dataAccess ?? (source as TitleScene)?.dataAccess;
#endif
        private static void FailBeforeLeaving(Exception error)
        {
            ChartExtMod.Log.Error("[CustomReload] request=" + _request + " preparation failed; old library retained: " + error);
            ReleaseCandidate(true); Phase = CustomLibraryReloadPhase.Idle; Report("重载失败，原曲库保持可用");
        }
        private static void BeginRecovery(Exception error)
        {
            _originalFailure = error;
            ChartExtMod.Log.Error("[CustomReload] request=" + _request + " phase=" + Phase +
                " stage=" + _menu.Stage + " failed; attempting restoration: " + error);
            _menu.BeginRecovery(() => _publication.Restore());
        }
        private static void RequireRestart(Exception error)
        {
            Phase = CustomLibraryReloadPhase.RestartRequired;
            Report("曲库恢复未完成，请重启游戏；本次会话已停用重载");
            ChartExtMod.Log.Error("[CustomReload] request=" + _request + " stage=" + _menu?.Stage +
                " recovery incomplete; restart required. Original failure: " + _originalFailure +
                "; recovery failure: " + error);
        }
        private static void Report(string message)
        {
            Status = message; _message = message; _showUntil = Time.realtimeSinceStartupAsDouble + 12;
#if LAYER_CANVAS
            Notice.Report(message, Phase == CustomLibraryReloadPhase.RestartRequired ? float.PositiveInfinity : 12f);
#endif
        }
#if LAYER_CANVAS
        private static readonly PlaybackNotice Notice = new("IFCE.Reload", 120);
        internal static void TickNotice()
        {
            if (_message == null) Notice.Clear();
            Notice.Tick();
        }
#else
        internal static void OnGUI()
        {
            if (Phase == CustomLibraryReloadPhase.RestartRequired || _message != null && Time.realtimeSinceStartupAsDouble < _showUntil)
                GUI.Box(new Rect(20, 120, Math.Min(Screen.width - 40, 1100), 75), _message ?? Status);
        }
#endif
        private static void ReleaseCandidate(bool releaseNext)
        {
            if (_job != null)
            {
                _job.Dispose();
                if (!_job.IsDisposalComplete) _cancelingJob = _job;
                _job = null;
            }
            _menu?.Dispose(); _menu = null;
            _publication?.Dispose(); _publication = null;
            _candidate?.Dispose(); _candidate = null;
            if (releaseNext) _next?.Dispose();
            _next = null; _previous = null; _source = null; _settings = null; _originalFailure = null;
        }
        internal static void Dispose()
        {
            ReleaseCandidate(!ReferenceEquals(_next, CustomSongRuntime.Generations.Active));
            Phase = CustomLibraryReloadPhase.Idle; _message = null; Status = "";
            _admissionFailureLogged = false;
#if LAYER_CANVAS
            Notice.Clear();
#endif
        }
    }
}
