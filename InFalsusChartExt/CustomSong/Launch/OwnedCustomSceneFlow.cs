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
using Il2Cpp_b;
using Il2Cpp_d;
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using TransitionLayer = Il2Cpp.SongTransitionLayer;
using SceneFlags = Il2Cpp._K;
#elif BEPINEX
using _b;
using _d;
using ifapp.Game;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using TransitionLayer = global::SongTransitionLayer;
using SceneFlags = GameCore::_K;
#endif

namespace InFalsusChartExt
{
    /// <summary>Complete custom-target copies of _wA and _Uk; originals remain the normal route.</summary>
    internal static class OwnedCustomSceneFlow
    {
        internal static _nG CopyPayload(_nG source)
        {
            if (source==null) throw new ArgumentNullException(nameof(source));
            // Complete 440-byte value inventory, copied through typed fields.
            // These are original request values, not startup graph objects.
            return new _nG {
                _GYA=source._GYA, _hYA=source._hYA, _HYA=source._HYA,
                _iYA=source._iYA, _IYA=source._IYA, _jYA=source._jYA, _JYA=source._JYA,
                _kYA=source._kYA, _KYA=source._KYA, _lYA=source._lYA,
                _LYA=source._LYA, _mYA=source._mYA, _MYA=source._MYA,
                _nYA=source._nYA, _NYA=source._NYA,
            };
        }
        private static void RefreshPayload(_nG target,_nG source)
        {
            target._GYA=source._GYA; target._hYA=source._hYA; target._HYA=source._HYA;
            target._iYA=source._iYA; target._IYA=source._IYA; target._jYA=source._jYA; target._JYA=source._JYA;
            target._kYA=source._kYA; target._KYA=source._KYA; target._lYA=source._lYA; target._LYA=source._LYA;
            target._mYA=source._mYA; target._MYA=source._MYA; target._nYA=source._nYA; target._NYA=source._NYA;
        }

        internal static bool Matches(CustomChartLaunchRequest request, _nG payload)
        {
            if (request?.Chart==null || payload==null) return false;
            return payload._LYA.Id.Value==request.Chart.Song.RuntimeSongId &&
                payload._mYA==request.Chart.Difficulty &&
                string.Equals(payload._LYA.BaseName,request.Chart.Song.BaseName,StringComparison.Ordinal);
        }

        internal delegate void PreparedLoadDelegate(ref _nG payload, SceneFlags flags, long generation, Action sourceEffects);

        internal static PreparedLoadDelegate PrepareLoad<TFromScene>(DataAccess access, Il2Cpp_K._NH settings,
            _nG initialPayload, CustomChartLaunchRequest request,
            Action<Exception> failure, Action<GameScene> bindReplay = null, Action<GameScene> trackReplayScene = null)
            where TFromScene : MonoBehaviour
        {
            if (!Matches(request,initialPayload))
                throw new InvalidOperationException("Custom final target/blueprint generation mismatch");
            if (access==null || settings==null || CoreScene._c==null || TransitionLayer._zB==null)
                throw new InvalidOperationException("Custom original loading context is unavailable");
            long installedGeneration=request.LibraryGeneration;
            _nG snapshot=CopyPayload(initialPayload);
            SongInfo song=snapshot._LYA;
            ChartDifficultyFlag difficulty=snapshot._mYA;
            string key=song.BaseName+request.Chart.Slot+".spc";
            var loaded=request.RetainCallback(DelegateSupport.ConvertDelegate<Il2CppSystem.Action<GameScene>>(
                new Action<GameScene>(target =>
                {
                    if (request.Phase!=CustomChartLaunchPhase.Submitted) return;
                    try
                    {
                        if (target==null || !Matches(request,GameScene._dN)) throw new InvalidOperationException("Custom loaded scene target changed");
                        trackReplayScene?.Invoke(target);
                        CustomSongRuntime.Select(request.Chart);
                        request.Install(installedGeneration);
                        using (SongTitleFontFallback.PrepareGameplayTitle(target, GameScene._dN._LYA.Id))
                            request.LoadModel(key, () => target._qk(key,request.Model));
                        SkynoteRuntime.RequireReady();
                        FreeGround.RequireReady();
                        if (bindReplay == null)
                            ReplayPlayerCapture.OnCustomChartInstalled(target, request);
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
                            target._eVA();
                            OwnedLoadingChartCredit.Complete(request.Id);
                            request.Complete();
                        }
                        else if (request.Phase==CustomChartLaunchPhase.Failed) request.Complete();
                    }
                    catch(Exception error) { OwnedLoadingChartCredit.Abort(request.Id); request.Fail(); Notify(failure,error); }
                })));
            return (ref _nG payload, SceneFlags flags, long generation, Action sourceEffects) =>
            {
            if (generation!=installedGeneration || !Matches(request,payload))
                throw new InvalidOperationException("Custom final target/blueprint generation mismatch");
            RefreshPayload(snapshot,payload);
            song=snapshot._LYA;
            if (request.Phase!=CustomChartLaunchPhase.Submitted) request.Submit(installedGeneration);
            sourceEffects?.Invoke();
            // Original _wA order: context -> crash metadata -> best result ->
            // original song/encounter transition -> two callbacks -> consume input.
            GameScene._dN=snapshot;
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_song_id",song.BaseName);
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_song_diff_raw",((byte)difficulty).ToString());
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_encounter_id_raw",((byte)snapshot._HYA.Value).ToString());
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("last_visual_flags_raw",((byte)flags).ToString());
            settings._vNA().TryGetResult(ref song,difficulty,out GameResultV4 best);
            var layer = TransitionLayer._zB;
            OwnedLoadingDifficultyAppearance.Clear();
            if (bindReplay != null)
                ReplayNativeWatch.BindCustomLoadingDifficulty(request, layer);
            using (SongTitleFontFallback.PrepareLoadingTitle(layer, song, difficulty, request))
            {
                if (snapshot._HYA.Value<=0 || ((byte)flags & 2)!=0)
                    layer._GA(ref song,difficulty,ref best,flags);
                else
                {
                    EncounterDetail encounter=access.EncounterDetails._amA(snapshot._HYA);
                    settings._xNA().TryGetResult(snapshot._HYA,out EncounterResult previous);
                    var hand=snapshot._NYA;
                    layer._hA(ref hand,ref song,difficulty,ref best,ref encounter,ref previous,flags);
                }
            }
            OwnedLoadingDifficultyAppearance.Apply(layer, request.Chart.Appearance, request.Chart.Slot);
            OwnedLoadingChartCredit.Begin(layer, request);
            try
            {
                CoreScene._c._Bj<TFromScene,GameScene>((_AB)6,null,loaded,completed,null);
                payload._IKA();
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
            _nG snapshot=CopyPayload(GameScene._dN);
            if (!Matches(request,snapshot) || installedGeneration!=request.LibraryGeneration || source._gN==null || CoreScene._c==null)
                throw new InvalidOperationException("Custom restart source/target changed");
            string key=snapshot._LYA.BaseName+request.Chart.Slot+".spc";
            var loaded=request.RetainCallback(DelegateSupport.ConvertDelegate<Il2CppSystem.Action<GameScene>>(
                new Action<GameScene>(target =>
                {
                    if (request.Phase!=CustomChartLaunchPhase.Submitted) return;
                    try
                    {
                        if (target==null || !Matches(request,GameScene._dN)) throw new InvalidOperationException("Custom restart loaded target changed");
                        CustomSongRuntime.Select(request.Chart);
                        request.Install(installedGeneration);
                        using (SongTitleFontFallback.PrepareGameplayTitle(target, snapshot._LYA.Id))
                            request.LoadModel(key, () => target._qk(key,request.Model));
                        SkynoteRuntime.RequireReady();
                        FreeGround.RequireReady();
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
                            var routine=new GameScene._UB(0) { _rO=target };
                            target.StartCoroutine(routine.Cast<Il2CppSystem.Collections.IEnumerator>());
                            request.Complete();
                        }
                        else if (request.Phase==CustomChartLaunchPhase.Failed) request.Complete();
                    }
                    catch(Exception error) { request.Fail(); Notify(failure,error); }
                })));
            request.Submit(installedGeneration);
            source._gN._kiA(0);
            Il2Cpp_J._zf._psA._oFA((Il2Cpp_J._fg)6,(Il2Cpp_J._IF._jF)8);
            CoreScene._c._Bj<GameScene,GameScene>((_AB)65,null,loaded,completed,null);
        }
        private static void Notify(Action<Exception> notify,Exception error)
        { try { notify?.Invoke(error); } catch { } }
    }
}
