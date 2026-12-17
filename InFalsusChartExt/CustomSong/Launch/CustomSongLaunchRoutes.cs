#if BEPINEX
extern alias GameCore;
#endif
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Discovery;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using IfceRef0008;
using IfceRef0063;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Input;
using Il2Cppifapp.Game.Scenes;
using Il2CppStr;
using SceneFlags=Il2Cpp.IfceRef0013;
#elif BEPINEX
using IfceRef0009;
#if LAYER_CANVAS
using IfceRef0401;
using ifapp.Game.Data;
using ifapp.Game.Input;
using ifapp.Game.Scenes;
using Str;
using SceneFlags=GameCore::IfceRef0009.IfceRef0402;
#else
using IfceRef0035;
using ifapp.Game.Data;
using ifapp.Game.Input;
using ifapp.Game.Scenes;
using Str;
using SceneFlags=GameCore::IfceRef0013;
#endif
#endif

namespace InFalsusChartExt
{
    internal static unsafe class CustomSongLaunchRoutes
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void SourceCall(IntPtr source,IntPtr method);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void LoadCall(IntPtr access,IntPtr settings,IntPtr payload,byte flags,IntPtr method);
        private static NativeDetourHook<SourceCall> _resultsHook,_restartHook;
        private static NativeDetourHook<LoadCall> _loadHook;
        private static SourceCall _resultsOriginal,_restartOriginal,_resultsReplacement,_restartReplacement;
        private static LoadCall _loadOriginal,_loadReplacement;
        private static IntPtr _songSelectMethod,_resultsMethod,_storyMethod,_resetPayload;
        private static IntPtr _resultPayloadField,_gamePayloadField;
        private static long _owner,_nextOwner,_reportedOwner=-1;
        private static CustomChartLaunchRequest _pending;
        private static OwnedCustomAnomalyVideo _video;
        private static OwnedCustomSongSelectFlow _songSelect;
        private static OwnedCustomSceneFlow.PreparedLoadDelegate _preparedLoad;
        private static int _expectedSource;
        private static bool _gameSubmitted,_storyLoaded;
        private static StorySongTransitionScene _storyScene;
        private static string _label;
        internal static bool HasPendingChartLaunch =>
            _pending != null && (!_pending.IsTerminal || _pending.HasNativeOwnership);
        internal static bool HasReloadBlocker =>
            ReplayNativeWatch.BlocksHotReload || PracticeRuntime.BlocksHotReload || HasPendingChartLaunch;
        internal static bool IsReady => StoryTransitionPlayNativePatch.IsInstalled &&
            _resultsHook?.IsHooked==true && _restartHook?.IsHooked==true && _loadHook?.IsHooked==true;

        internal static void Install()
        {
            if (_loadHook!=null || !BuildProfile.Supports(NativeCapability.CustomSong)) return;
            try
            {
                CheckPayloadLayout();
                _resultPayloadField=IL2CPP.GetIl2CppField(Il2CppClassPointerStore<ResultsScene>.NativeClassPtr,"IfceLookup0074");
                _gamePayloadField=IL2CPP.GetIl2CppField(Il2CppClassPointerStore<GameScene>.NativeClassPtr,"IfceLookup0075");
                if(_resultPayloadField==IntPtr.Zero || _gamePayloadField==IntPtr.Zero) throw new MissingFieldException("custom source payload");
                _songSelectMethod=GenericMethod(typeof(SongSelectScene));
                _resultsMethod=GenericMethod(typeof(ResultsScene));
                _storyMethod=GenericMethod(typeof(StorySongTransitionScene));
                _resetPayload=(IntPtr)(typeof(IfceRef0064).GetField("IfceLookup0076",BindingFlags.Static|BindingFlags.NonPublic)
                    ?.GetValue(null) ?? IntPtr.Zero);
                if (_resetPayload==IntPtr.Zero) throw new MissingMethodException("IfceLookup0077.IfceLookup0078 value reset");
                _resultsReplacement=Results; _restartReplacement=Restart; _loadReplacement=Load;
                _resultsHook=Attach("customResultsReplay",_resultsReplacement); _resultsOriginal=_resultsHook.Trampoline;
                _restartHook=Attach("customGameRestart",_restartReplacement); _restartOriginal=_restartHook.Trampoline;
                if(NativeAbiProfileStore.Selected==null || !NativeAbiProfileStore.Selected.PatchTargets.TryGetValue("customSharedLoad",out var loadProfile))
                    throw new InvalidOperationException("Custom shared profile missing");
                IntPtr loadEntry=CustomClosedLoadEntry.Resolve(loadProfile,Il2CppClassPointerStore.GetNativeClassPointer(typeof(IfceRef0065)),
                    _songSelectMethod,_resultsMethod,_storyMethod);
                _loadHook=AttachAt("customSharedLoad",_loadReplacement,loadEntry); _loadOriginal=_loadHook.Trampoline;
                if (!IsReady) throw new InvalidOperationException("custom source dispatch is incomplete");
                ChartExtMod.Log.Msg("[CustomSong] validated custom launch routes installed");
            }
            catch(Exception error)
            {
                Uninstall();
                BuildProfile.DisableCapabilities(NativeCapability.CustomSong,"validated custom routes: "+error.Message);
                ChartExtMod.Log.Error("[CustomSong] validated custom routes unavailable: "+error);
            }
        }
        private static NativeDetourHook<T> Attach<T>(string key,T replacement) where T : Delegate
        {
            IntPtr target=NativePatchTargetResolver.ResolveNative(key);
            if(target==IntPtr.Zero) throw new InvalidOperationException(key+": "+NativePatchTargetResolver.DescribeNativeFailure(key));
            return AttachAt(key,replacement,target);
        }
        private static NativeDetourHook<T> AttachAt<T>(string key,T replacement,IntPtr target) where T : Delegate
        {
            if(target==IntPtr.Zero) throw new InvalidOperationException(key+" verified native entry is missing");
            var hook=new NativeDetourHook<T> { Target=target,DetourDelegate=replacement };
            hook.Attach();
            if(!hook.IsHooked) { hook.Detach(); throw new InvalidOperationException(key+" detour attach failed"); }
            return hook;
        }
        internal static bool TrySongSelect(IntPtr pointer)
        {
            bool owned=false;
            try
            {
                if(pointer==IntPtr.Zero) return false;
                var source=new SongSelectScene(pointer);
                if(source.IfceRef0066==null || source.IfceRef0067<0 || source.IfceRef0067>=source.IfceRef0066.Count) return false;
                SongInfo song=source.IfceRef0066[source.IfceRef0067].IfceRef0068;
                if(!CustomSongRuntime.TryGetSongByRuntimeId(song.Id.Value,out _)) return false;
                owned=true;
                if(!IsReady) throw new InvalidOperationException("自制谱加载能力未就绪");
                if (StoryTransitionLaunchRuntime.OwnsCustomSource(source)) return true;
                if(!BeginOwner(source)) return true;
                long owner=_owner;
                if(!source.IfceRef0069())
                {
                    _songSelect=new OwnedCustomSongSelectFlow(source,null,null,()=>_owner==owner,error=>Report(source,error));
                    _songSelect.ShowUnavailable(); return true;
                }
                if (StoryTransitionLaunchRuntime.StoryReplayMode)
                {
                    _expectedSource = 3;
                    StoryTransitionLaunchRuntime.StartCustomChallenge(source, song, source.IfceRef0057,
                        CustomSongRuntime.ValidatedGeneration);
                    return true;
                }
                IfceRef0064 payload=OwnedCustomSongSelectFlow.PreparePayload(source);
                _pending=Create(source,payload); _expectedSource=1;
                _songSelect=new OwnedCustomSongSelectFlow(source,payload,_pending,()=>_owner==owner,error=>Report(source,error));
                _preparedLoad=_songSelect.PreparedLoad;
                _songSelect.Begin(); return true;
            }
            catch(Exception error)
            {
                if(owned) Report(pointer==IntPtr.Zero ? null : new SongSelectScene(pointer),error);
                return owned;
            }
        }
        private static bool BeginOwner(Component source)
        {
            if (_video != null)
            {
                if (VideoSourceIsCurrent(_video)) return false;
                EndVideo(OwnedCustomAnomalyVideo.End.Cancel);
            }
            if(_pending!=null && !_pending.IsTerminal)
            {
                if((_pending.Phase==CustomChartLaunchPhase.Instantiated || _pending.Phase==CustomChartLaunchPhase.Confirming) &&
                    _songSelect?.IsCurrentSource==true) return false;
                if(_pending.Phase==CustomChartLaunchPhase.Submitted || _pending.Phase==CustomChartLaunchPhase.Installed)
                {
                    if(!(_storyLoaded && !_gameSubmitted && source is SongSelectScene)) return false;
                    _pending.AbandonReturnedStory();
                }
                else _pending.Cancel();
            }
            _pending?.Dispose(); _pending=null; _songSelect=null; _preparedLoad=null;
            _storyScene=null; _storyLoaded=false; _gameSubmitted=false; _expectedSource=0;
#if LAYER_CANVAS
            CustomSongLaunchNotice.Clear();
#endif
            _owner=++_nextOwner; _label="custom chart";
            return true;
        }
        private static CustomChartLaunchRequest Create(Component source,IfceRef0064 payload,
            bool immediateRestart=false, bool fromRehearsal=false)
        {
            SongInfo info=payload.IfceRef0070;
            if(!CustomSongRuntime.TryGetSongByRuntimeId(info.Id.Value,out var song) ||
                !string.Equals(info.BaseName,song.BaseName,StringComparison.Ordinal))
                throw new InvalidOperationException("自制谱目标身份不匹配");
            CustomChartPlan chart=null;
            foreach(var candidate in song.Charts) if(candidate.Difficulty==payload.IfceRef0071) { chart=candidate; break; }
            _label=song.Config.Id+" / "+payload.IfceRef0071;
            if(chart==null || !CustomSongRuntime.TryGetValidatedChart(chart,out var blueprint))
                throw new InvalidOperationException("该难度未通过本次启动检查；修复文件后重启，详情见启动日志");
            if(blueprint.LibraryGeneration!=CustomSongRuntime.ValidatedGeneration)
                throw new InvalidOperationException("自制谱库代次已变化");
            bool anomalyEnabled = immediateRestart
                ? CustomPreparedBindingScope.IsAnomalyEnabled(blueprint)
                : fromRehearsal || StoryTransitionLaunchRuntime.StoryReplayMode;
            return CustomChartLaunchRequest.Instantiate(source,chart,blueprint,anomalyEnabled);
        }
        private static void Results(IntPtr pointer,IntPtr method)
        {
            try
            {
                if (pointer != IntPtr.Zero && ReplayNativeWatch.TryRetry(new ResultsScene(pointer)))
                    return;
            }
            catch (Exception error) { SafeLog(error); }
            if(!OwnsStaticPayload(_resultPayloadField)) { _resultsOriginal(pointer,method); return; }
            bool owned=false;
            try
            {
                IfceRef0064 payload=ResultsScene.IfceRef0072;
                owned=true; var source=new ResultsScene(pointer);
                if(!BeginOwner(source)) return;
                _pending=Create(source,payload);
                bool story=payload.IfceRef0073.IfceRef0074() && !string.IsNullOrEmpty(payload.IfceRef0075.SongId);
                _expectedSource=story ? 3 : 2;
                _preparedLoad=story
                    ? OwnedCustomSceneFlow.PrepareLoad<StorySongTransitionScene>(source.dataAccess,IfceRef0012.IfceRef0043.IfceRef0044,payload,_pending,error=>Report(source,error))
                    : OwnedCustomSceneFlow.PrepareLoad<ResultsScene>(source.dataAccess,IfceRef0012.IfceRef0043.IfceRef0044,payload,_pending,error=>Report(source,error));
                var request = _pending;
                if (!TryPlayAnomaly(source, request, () => OwnedCustomSceneFlow.Matches(request, ResultsScene.IfceRef0072),
                    _ => ContinueResults(source, payload, story)))
                    ContinueResults(source, payload, story);
            }
            catch(Exception error) { if(owned) Report(pointer==IntPtr.Zero ? null : new ResultsScene(pointer),error); else SafeLog(error); }
        }
        private static void ContinueResults(ResultsScene source, IfceRef0064 payload, bool story)
        {
            Il2CppSystem.Action<StorySongTransitionScene> loaded=null;
            if(story)
            {
                long owner=_owner;
                loaded=_pending.RetainCallback(DelegateSupport.ConvertDelegate<Il2CppSystem.Action<StorySongTransitionScene>>(
                    new Action<StorySongTransitionScene>(target=>
                    { if(owner!=_owner) return; try { if(target==null) throw new InvalidOperationException("story transition missing"); _storyScene=target; _storyLoaded=true; } catch(Exception error) { Report(source,error); } })));
                _pending.Submit(CustomSongRuntime.ValidatedGeneration);
            }
            IfceRef0002.IfceRef0076.IfceRef0077.IfceRef0078(source.IfceRef0079,1.0);
            IfceRef0002.IfceRef0076.IfceRef0077.IfceRef0080((IfceRef0002.IfceRef0081)5,(IfceRef0002.IfceRef0033.IfceRef0082)8);
            if(story)
            {
                StorySongTransitionScene.IfceRef0083(ref payload,0);
#if LAYER_CANVAS
                CoreScene.IfceRef0403.IfceRef0085<StorySongTransitionScene>((IfceRef0086)2,null,loaded,null,null);
#else
                CoreScene.IfceRef0084.IfceRef0085<StorySongTransitionScene>((IfceRef0086)2,null,loaded,null,null);
#endif
            }
            else IfceRef0065.IfceRef0087<ResultsScene>(source.dataAccess,IfceRef0012.IfceRef0043.IfceRef0044,ref payload,(SceneFlags)0);
        }
        private static void Restart(IntPtr pointer,IntPtr method)
        {
            if(!OwnsStaticPayload(_gamePayloadField)) { _restartOriginal(pointer,method); return; }
            bool owned=false;
            try
            {
                IfceRef0064 payload=GameScene.IfceRef0088;
                owned=true; var source=new GameScene(pointer);
                if(!BeginOwner(source)) return;
                _pending=Create(source,payload,immediateRestart:true); _expectedSource=4;
                OwnedCustomSceneFlow.Restart(source,_pending,CustomSongRuntime.ValidatedGeneration,error=>Report(source,error));
                _gameSubmitted=true;
            }
            catch(Exception error) { if(owned) Report(pointer==IntPtr.Zero ? null : new GameScene(pointer),error); else SafeLog(error); }
        }
        private static void Load(IntPtr access,IntPtr settings,IntPtr payload,byte flags,IntPtr method)
        {
            if(payload==IntPtr.Zero || !CustomSongRuntime.TryGetSongByRuntimeId((ushort)Marshal.ReadInt16(payload,360),out _))
            { _loadOriginal(access,settings,payload,flags,method); return; }
            bool owned=false;
            long requestId = 0;
            try
            {
                owned=true;
                int kind=method==_songSelectMethod ? 1 : method==_resultsMethod ? 2 : method==_storyMethod ? 3 : 0;
                if (kind == 3 && _expectedSource == 3 && _pending == null && !_gameSubmitted)
                {
                    var selected = new IfceRef0064(IL2CPP.il2cpp_value_box(
                        Il2CppClassPointerStore<IfceRef0064>.NativeClassPtr, payload));
                    var challenge = StoryTransitionLaunchRuntime.FindCustomChallenge(selected);
                    if (challenge == null)
                        throw new InvalidOperationException("自制谱重演的最终选档来源已失效");
                    _storyScene = challenge;
                    _storyLoaded = true;
                    _pending = Create(challenge, selected, fromRehearsal: true);
                    _preparedLoad = OwnedCustomSceneFlow.PrepareLoad<StorySongTransitionScene>(
                        challenge.dataAccess, IfceRef0012.IfceRef0043.IfceRef0044, selected, _pending,
                        error => Report(challenge, error));
                }
                if(kind==0 || kind!=_expectedSource || _pending==null || _preparedLoad==null || _gameSubmitted ||
                    _pending.IsTerminal || _pending.LibraryGeneration!=CustomSongRuntime.ValidatedGeneration)
                    throw new InvalidOperationException("自制谱缺少合法的同代开始请求，拒绝模板回落");
                if(kind==3 && (!_storyLoaded || _storyScene==null || !_storyScene.gameObject.scene.isLoaded))
                    throw new InvalidOperationException("自制谱剧情源未就绪");
                var input=new IfceRef0064(IL2CPP.il2cpp_value_box(Il2CppClassPointerStore<IfceRef0064>.NativeClassPtr,payload));
                if(!OwnedCustomSceneFlow.Matches(_pending,input)) throw new InvalidOperationException("最终自制谱目标与已准备模型不一致");
                requestId = _pending.Id;
                _gameSubmitted=true;
                _preparedLoad(ref input,(SceneFlags)flags,CustomSongRuntime.ValidatedGeneration,null);
                IntPtr exception=IntPtr.Zero;
                IL2CPP.il2cpp_runtime_invoke(_resetPayload,payload,null,ref exception);
                Il2CppException.RaiseExceptionIfNecessary(exception);
            }
            catch(Exception error)
            {
                OwnedLoadingChartCredit.Abort(requestId);
                if(owned) Report(_storyScene,error); else SafeLog(error);
            }
        }
        private static void CheckPayloadLayout()
        {
            IntPtr klass=Il2CppClassPointerStore<IfceRef0064>.NativeClassPtr; uint alignment=0;
#if LAYER_CANVAS
            if(klass==IntPtr.Zero || IL2CPP.il2cpp_class_value_size(klass,ref alignment)!=456 ||
                InteropUtil.FieldOffset(klass,"IfceLookup0079")-NativeLayoutCatalog.BoxedValueHeader!=360 ||
                InteropUtil.FieldOffset(klass,"IfceLookup0080")-NativeLayoutCatalog.BoxedValueHeader!=440)
#else
            if(klass==IntPtr.Zero || IL2CPP.il2cpp_class_value_size(klass,ref alignment)!=440 ||
                InteropUtil.FieldOffset(klass,"IfceLookup0079")-NativeLayoutCatalog.BoxedValueHeader!=360 ||
                InteropUtil.FieldOffset(klass,"IfceLookup0080")-NativeLayoutCatalog.BoxedValueHeader!=432)
#endif
                throw new InvalidOperationException("custom final target layout mismatch");
            IntPtr song=Il2CppClassPointerStore<SongInfo>.NativeClassPtr;
            if(InteropUtil.FieldOffset(song,"Id")-NativeLayoutCatalog.BoxedValueHeader!=0)
                throw new InvalidOperationException("custom SongInfo identity layout mismatch");
        }
        private static bool OwnsStaticPayload(IntPtr field)
        {
#if LAYER_CANVAS
            // Read the verified 456-byte native value into a short-lived stack
            // buffer just to inspect its primitive id. No boxed graph/GC handle.
            byte* value=stackalloc byte[456];
#else
            // Read the verified 440-byte native value into a short-lived stack
            // buffer just to inspect its primitive id. No boxed graph/GC handle.
            byte* value=stackalloc byte[440];
#endif
            IL2CPP.il2cpp_field_static_get_value(field,value);
            return CustomSongRuntime.TryGetSongByRuntimeId(*(ushort*)(value+360),out _);
        }
        private static IntPtr GenericMethod(Type source)
        {
            Type store=null;
            foreach(Type type in typeof(IfceRef0065).GetNestedTypes(BindingFlags.NonPublic|BindingFlags.Public))
                if(type.Name.StartsWith("IfceLookup0081",StringComparison.Ordinal))
                { if(store!=null) throw new InvalidOperationException("ambiguous custom load generic store"); store=type; }
            IntPtr method=(IntPtr)(store?.MakeGenericType(source).GetField("Pointer",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.GetValue(null) ?? IntPtr.Zero);
            if(method==IntPtr.Zero) throw new MissingMethodException("custom generic IfceLookup0082: "+source.Name);
            return method;
        }
        internal static void Tick()
        {
            OwnedRehearsalBanner.RetireDisposed();
            if (_video != null)
            {
                var result = _video.Tick();
                if (result != OwnedCustomAnomalyVideo.End.Pending) EndVideo(result);
            }
            OwnedLoadingChartCredit.Tick();
            OwnedLoadingDifficultyAppearance.Tick();
            if(_pending?.IsTerminal==true) { _pending.Dispose(); _pending=null; _songSelect=null; _preparedLoad=null; _storyScene=null; }
        }

        private static bool TryPlayAnomaly(InputReceiver source, CustomChartLaunchRequest request,
            Func<bool> targetMatches, Action<OwnedRehearsalBanner> resume)
        {
            if (!ReferenceEquals(_pending, request) || !request.AnomalyEnabled ||
                !OwnedCustomAnomalyVideo.IsBeforeSubmit(request.Phase)) return false;
            if (_video != null) return true;
            var generation = CustomSongRuntime.Generations.Active;
            if (!request.TryGetAnomalyVideo(generation, out string path, out string problem))
            {
                ReportAnomaly(problem);
                return false;
            }
            try
            {
                _video = new OwnedCustomAnomalyVideo(source, request, path, targetMatches, resume, generation, source is ResultsScene);
                return true;
            }
            catch (Exception error) { ReportAnomaly(error.Message); return false; }
        }

        internal static void DrawAnomaly() => _video?.OnGUI();
        internal static void CancelAnomaly()
        {
            EndVideo(OwnedCustomAnomalyVideo.End.Cancel);
        }

        private static bool VideoSourceIsCurrent(OwnedCustomAnomalyVideo video)
        {
            try { return ReferenceEquals(_pending, video.Request) && video.IsCurrent; }
            catch { return false; }
        }

        private static void EndVideo(OwnedCustomAnomalyVideo.End end)
        {
            var video = _video;
            if (video == null) return;
            _video = null;
            bool continuing = OwnedCustomAnomalyVideo.CanResume(end, VideoSourceIsCurrent(video), video.OwnsInput);
            bool nativeHandoff = video.Request.Phase == CustomChartLaunchPhase.Submitted ||
                video.Request.Phase == CustomChartLaunchPhase.Installed;
            var banner = continuing ? video.TakeStartedBanner() : null;
            video.Release(continuing || nativeHandoff);
            if (!continuing)
            {
                if (OwnedCustomAnomalyVideo.IsBeforeSubmit(video.Request.Phase)) video.Request.Cancel();
                return;
            }
            ReportAnomaly(video.Problem ?? (end == OwnedCustomAnomalyVideo.End.Failed ? "anomaly video failed to decode" : null));
            try { video.Resume(banner); }
            catch (Exception error)
            {
                banner?.Dispose();
                video.Release(false);
                Report(null, error);
            }
        }

        private static void ReportAnomaly(string problem)
        {
            if (problem == null) return;
            try { ChartExtMod.Log.Warning("[CustomSong] Anomaly intro unavailable for " + _label + ": " + problem); }
            catch { }
        }
        private static void Report(Component source,Exception error)
        {
            _pending?.Fail();
            try { if(source is SongSelectScene select) select.DisableInputEvents=false; } catch { }
            if(_reportedOwner==_owner) return; _reportedOwner=_owner;
            string message=_label+": "+error.Message;
            SafeLog(new InvalidOperationException(message,error)); CustomSongLaunchNotice.Report(message);
        }
        private static void SafeLog(Exception error)
        { try { ChartExtMod.Log.Error("[CustomSong] start refused: "+error); } catch { } }
        internal static void Uninstall()
        {
            CancelAnomaly();
            OwnedLoadingChartCredit.Clear();
            OwnedLoadingDifficultyAppearance.Clear();
#if LAYER_CANVAS
            CustomSongLaunchNotice.Clear();
#endif
            ++_owner;
            _pending?.Dispose(); _pending=null; _songSelect=null; _preparedLoad=null; _storyScene=null;
            try { _loadHook?.Detach(); } catch { } try { _restartHook?.Detach(); } catch { } try { _resultsHook?.Detach(); } catch { }
            _loadHook=null; _restartHook=null; _resultsHook=null;
            _resultsOriginal=null; _restartOriginal=null; _loadOriginal=null;
            _resultsReplacement=null; _restartReplacement=null; _loadReplacement=null;
        }
    }
    internal static class CustomSongLaunchNotice
    {
#if LAYER_CANVAS
        private static readonly PlaybackNotice View = new("IFCE.LaunchNotice", 20);
        internal static void Report(string message) => View.Report("自制谱无法开始\n" + message, 10);
        internal static void Tick() => View.Tick();
        internal static void Clear() => View.Clear();
#else
        private static string _message; private static float _until;
        internal static void Report(string message) { _message="自制谱无法开始\n"+message; _until=Time.realtimeSinceStartup+10; }
        internal static void OnGUI()
        {
            if(_message==null) return;
            if(Time.realtimeSinceStartup>=_until) { _message=null; return; }
            GUI.Box(new Rect(20,20,Math.Min(Screen.width-40,1100),90),_message);
        }
#endif
    }
}
