#if BEPINEX
extern alias GameCore;
#endif
using System;
using UnityEngine;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using InFalsusChartExt.CustomSong.Install;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using IfceRef0008;
using IfceRef0063;
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
#if LAYER_CANVAS
using TransitionLayer = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
#else
using TransitionLayer = Il2Cpp.SongTransitionLayer;
#endif
#if LAYER_CANVAS
using SceneFlags = IfceRef0008.IfceRef0402;
#else
using SceneFlags = Il2Cpp.IfceRef0013;
#endif
#elif BEPINEX
using IfceRef0009;
#if LAYER_CANVAS
using IfceRef0401;
using ifapp.Game;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using TransitionLayer = global::ifapp.Game.UI.LayerCanvas.LayerCanvasSongTransitionLayer;
using SceneFlags = GameCore::IfceRef0009.IfceRef0402;
#else
using IfceRef0035;
using ifapp.Game;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using TransitionLayer = global::SongTransitionLayer;
using SceneFlags = GameCore::IfceRef0013;
#endif
#endif

namespace InFalsusChartExt
{
    /// <summary>Complete custom-target copies of _wA and _Uk; originals remain the normal route.</summary>
    internal static class OwnedCustomSceneFlow
    {
        internal static IfceRef0064 CopyPayload(IfceRef0064 source)
        {
            if (source==null) throw new ArgumentNullException(nameof(source));
#if LAYER_CANVAS
            // Complete 456-byte value inventory, copied through typed fields.
#else
            // Complete 440-byte value inventory, copied through typed fields.
#endif
            // These are original request values, not startup graph objects.
            return new IfceRef0064 {
                IfceRef0073=source.IfceRef0073, IfceRef0075=source.IfceRef0075, IfceRef0116=source.IfceRef0116,
                IfceRef0117=source.IfceRef0117, IfceRef0118=source.IfceRef0118, IfceRef0119=source.IfceRef0119, IfceRef0120=source.IfceRef0120,
                IfceRef0121=source.IfceRef0121, IfceRef0122=source.IfceRef0122, IfceRef0123=source.IfceRef0123,
                IfceRef0070=source.IfceRef0070, IfceRef0071=source.IfceRef0071, IfceRef0124=source.IfceRef0124,
                IfceRef0125=source.IfceRef0125, IfceRef0126=source.IfceRef0126,
#if LAYER_CANVAS
                IfceRef0411=source.IfceRef0411, IfceRef0412=source.IfceRef0412,
#endif
            };
        }
        private static void RefreshPayload(IfceRef0064 target,IfceRef0064 source)
        {
            target.IfceRef0073=source.IfceRef0073; target.IfceRef0075=source.IfceRef0075; target.IfceRef0116=source.IfceRef0116;
            target.IfceRef0117=source.IfceRef0117; target.IfceRef0118=source.IfceRef0118; target.IfceRef0119=source.IfceRef0119; target.IfceRef0120=source.IfceRef0120;
            target.IfceRef0121=source.IfceRef0121; target.IfceRef0122=source.IfceRef0122; target.IfceRef0123=source.IfceRef0123; target.IfceRef0070=source.IfceRef0070;
            target.IfceRef0071=source.IfceRef0071; target.IfceRef0124=source.IfceRef0124; target.IfceRef0125=source.IfceRef0125; target.IfceRef0126=source.IfceRef0126;
#if LAYER_CANVAS
            target.IfceRef0411=source.IfceRef0411; target.IfceRef0412=source.IfceRef0412;
#endif
        }

        internal static bool Matches(CustomChartLaunchRequest request, IfceRef0064 payload)
        {
            if (request?.Chart==null || payload==null) return false;
            return payload.IfceRef0070.Id.Value==request.Chart.Song.RuntimeSongId &&
                payload.IfceRef0071==request.Chart.Difficulty &&
                string.Equals(payload.IfceRef0070.BaseName,request.Chart.Song.BaseName,StringComparison.Ordinal);
        }

        internal delegate void PreparedLoadDelegate(ref IfceRef0064 payload, SceneFlags flags, long generation, Action sourceEffects);

        internal static PreparedLoadDelegate PrepareLoad<TFromScene>(DataAccess access, IfceRef0012.IfceRef0043 settings,
            IfceRef0064 initialPayload, CustomChartLaunchRequest request,
            Action<Exception> failure, Action<GameScene> bindReplay = null, Action<GameScene> trackReplayScene = null)
            where TFromScene : MonoBehaviour
        {
            if (!Matches(request,initialPayload))
                throw new InvalidOperationException("Custom final target/blueprint generation mismatch");
#if LAYER_CANVAS
            if (access==null || settings==null || CoreScene.IfceRef0403==null || TransitionLayer.IfceRef0127==null)
#else
            if (access==null || settings==null || CoreScene.IfceRef0084==null || TransitionLayer.IfceRef0127==null)
#endif
                throw new InvalidOperationException("Custom original loading context is unavailable");
            long installedGeneration=request.LibraryGeneration;
            IfceRef0064 snapshot=CopyPayload(initialPayload);
            SongInfo song=snapshot.IfceRef0070;
            ChartDifficultyFlag difficulty=snapshot.IfceRef0071;
            string key=song.BaseName+request.Chart.Slot+".spc";
            var loaded=request.RetainCallback(DelegateSupport.ConvertDelegate<Il2CppSystem.Action<GameScene>>(
                new Action<GameScene>(target =>
                {
                    if (request.Phase!=CustomChartLaunchPhase.Submitted) return;
                    try
                    {
                        if (target==null || !Matches(request,GameScene.IfceRef0088)) throw new InvalidOperationException("Custom loaded scene target changed");
                        trackReplayScene?.Invoke(target);
                        CustomSongRuntime.Select(request.Chart);
                        request.Install(installedGeneration);
                        using (SongTitleFontFallback.PrepareGameplayTitle(target, GameScene.IfceRef0088.IfceRef0070.Id))
                            request.LoadModel(key, () => target.IfceRef0128(key,request.Model));
                        SkynoteRuntime.RequireReady();
                        FreeGround.RequireReady();
                        if (bindReplay == null)
                        {
                            CustomRatingRun.Begin(target, request.Chart);
                            ReplayPlayerCapture.OnCustomChartInstalled(target, request);
                        }
                        else
                            bindReplay(target);
                        DifficultyPageAppearance.ApplyGameplay(target, request.Chart);
                    }
                    catch(Exception error) { OwnedLoadingChartCredit.Abort(request.Id); request.Fail(); Notify(failure,error); }
                })));
            var completed=request.RetainCallback(DelegateSupport.ConvertDelegate<Il2CppSystem.Action<GameScene>>(
                new Action<GameScene>(target =>
                {
                    try
                    {
                        if (bindReplay != null)
                            ReplayNativeWatch.CompleteCustomLoadingDifficulty(request);
                        if (request.Phase==CustomChartLaunchPhase.Installed)
                        {
                            if (target==null) throw new InvalidOperationException("Custom completion scene missing");
                            target.IfceRef0129();
                            OwnedLoadingChartCredit.Complete(request.Id);
                            request.Complete();
                        }
                        else if (request.Phase==CustomChartLaunchPhase.Failed) request.Complete();
                    }
                    catch(Exception error) { OwnedLoadingChartCredit.Abort(request.Id); request.Fail(); Notify(failure,error); }
                })));
            return (ref IfceRef0064 payload, SceneFlags flags, long generation, Action sourceEffects) =>
            {
            if (generation!=installedGeneration || !Matches(request,payload))
                throw new InvalidOperationException("Custom final target/blueprint generation mismatch");
            RefreshPayload(snapshot,payload);
            song=snapshot.IfceRef0070;
            if (request.Phase!=CustomChartLaunchPhase.Submitted) request.Submit(installedGeneration);
            sourceEffects?.Invoke();
            // Original _wA order: context -> crash metadata -> best result ->
            // original song/encounter transition -> two callbacks -> consume input.
            GameScene.IfceRef0088=snapshot;
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_song_id",song.BaseName);
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_song_diff_raw",((byte)difficulty).ToString());
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_encounter_id_raw",((byte)snapshot.IfceRef0116.Value).ToString());
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_visual_flags_raw",((byte)flags).ToString());
            settings.IfceRef0130().TryGetResult(ref song,difficulty,out GameResultV4 best);
            var layer = TransitionLayer.IfceRef0127;
            OwnedLoadingDifficultyAppearance.Clear();
#if LAYER_CANVAS
            OwnedLoadingChartCredit.Clear();
#endif
            if (bindReplay != null)
                ReplayNativeWatch.BindCustomLoadingDifficulty(request, layer);
            using (SongTitleFontFallback.PrepareLoadingTitle(layer, song, difficulty, request))
            {
                if (snapshot.IfceRef0116.Value<=0 || ((byte)flags & 2)!=0)
                    layer.IfceRef0131(ref song,difficulty,ref best,flags);
                else
                {
                    EncounterDetail encounter=access.EncounterDetails.IfceRef0132(snapshot.IfceRef0116);
                    settings.IfceRef0133().TryGetResult(snapshot.IfceRef0116,out EncounterResult previous);
                    var hand=snapshot.IfceRef0126;
#if LAYER_CANVAS
                    layer.IfceRef0406(ref hand,ref song,difficulty,ref best,ref encounter,ref previous,flags);
#else
                    layer.IfceRef0023(ref hand,ref song,difficulty,ref best,ref encounter,ref previous,flags);
#endif
                }
            }
            OwnedLoadingDifficultyAppearance.Apply(layer, request.Chart.Appearance, request.Chart.Slot);
#if LAYER_CANVAS
            OwnedLoadingChartCredit.Begin(layer, request, song, difficulty);
#else
            OwnedLoadingChartCredit.Begin(layer, request);
#endif
            try
            {
#if LAYER_CANVAS
                CoreScene.IfceRef0403.IfceRef0134<TFromScene,GameScene>((IfceRef0086)6,null,loaded,completed,null);
#else
                CoreScene.IfceRef0084.IfceRef0134<TFromScene,GameScene>((IfceRef0086)6,null,loaded,completed,null);
#endif
                payload.IfceRef0135();
            }
            catch
            {
                OwnedLoadingDifficultyAppearance.Clear();
                OwnedLoadingChartCredit.Abort(request.Id);
                SongTitleFontFallback.EndLoading(request);
                throw;
            }
            };
        }

        internal static void Restart(GameScene source, CustomChartLaunchRequest request,
            long installedGeneration, Action<Exception> failure)
        {
            IfceRef0064 snapshot=CopyPayload(GameScene.IfceRef0088);
#if LAYER_CANVAS
            if (!Matches(request,snapshot) || installedGeneration!=request.LibraryGeneration || source.IfceRef0136==null || CoreScene.IfceRef0403==null)
#else
            if (!Matches(request,snapshot) || installedGeneration!=request.LibraryGeneration || source.IfceRef0136==null || CoreScene.IfceRef0084==null)
#endif
                throw new InvalidOperationException("Custom restart source/target changed");
            string key=snapshot.IfceRef0070.BaseName+request.Chart.Slot+".spc";
            var loaded=request.RetainCallback(DelegateSupport.ConvertDelegate<Il2CppSystem.Action<GameScene>>(
                new Action<GameScene>(target =>
                {
                    if (request.Phase!=CustomChartLaunchPhase.Submitted) return;
                    try
                    {
                        if (target==null || !Matches(request,GameScene.IfceRef0088)) throw new InvalidOperationException("Custom restart loaded target changed");
                        CustomSongRuntime.Select(request.Chart);
                        request.Install(installedGeneration);
                        using (SongTitleFontFallback.PrepareGameplayTitle(target, snapshot.IfceRef0070.Id))
                            request.LoadModel(key, () => target.IfceRef0128(key,request.Model));
                        SkynoteRuntime.RequireReady();
                        FreeGround.RequireReady();
                        CustomRatingRun.Begin(target, request.Chart);
                        ReplayPlayerCapture.OnCustomChartInstalled(target, request);
                        DifficultyPageAppearance.ApplyGameplay(target, request.Chart);
                    }
                    catch(Exception error) { request.Fail(); Notify(failure,error); }
                })));
            var completed=request.RetainCallback(DelegateSupport.ConvertDelegate<Il2CppSystem.Action<GameScene>>(
                new Action<GameScene>(target =>
                {
                    try
                    {
                        if (request.Phase==CustomChartLaunchPhase.Installed)
                        {
                            if (target==null) throw new InvalidOperationException("Custom restart completion scene missing");
                            // Original _CM creates _UB; _rk creates a different
                            // enumerator. Never substitute it by similar name.
                            var routine=new GameScene.IfceRef0137(0) { IfceRef0138=target };
                            target.StartCoroutine(routine.Cast<Il2CppSystem.Collections.IEnumerator>());
                            request.Complete();
                        }
                        else if (request.Phase==CustomChartLaunchPhase.Failed) request.Complete();
                    }
                    catch(Exception error) { request.Fail(); Notify(failure,error); }
                })));
            request.Submit(installedGeneration);
            source.IfceRef0136.IfceRef0139(0);
            IfceRef0002.IfceRef0076.IfceRef0077.IfceRef0080((IfceRef0002.IfceRef0081)6,(IfceRef0002.IfceRef0033.IfceRef0082)8);
#if LAYER_CANVAS
            CoreScene.IfceRef0403.IfceRef0134<GameScene,GameScene>((IfceRef0086)65,null,loaded,completed,null);
#else
            CoreScene.IfceRef0084.IfceRef0134<GameScene,GameScene>((IfceRef0086)65,null,loaded,completed,null);
#endif
        }
        private static void Notify(Action<Exception> notify,Exception error)
        { try { notify?.Invoke(error); } catch { } }
    }
}
