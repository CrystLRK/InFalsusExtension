#if BEPINEX
extern alias GameCore;
#endif
using System;
using UnityEngine;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using Il2Cpp_b;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Common;
using Il2Cppifapp.Game.UI.Settings;
using TextKey=Il2CppStr.Strings.Key;
using ModalIcon=Il2Cpp_m._yi;
using SettingsPages=Il2Cpp_B._Db;
using SceneFlags=Il2Cpp._K;
#elif BEPINEX
using _b;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
using ifapp.Game.UI.Settings;
using TextKey=Str.Strings.Key;
using ModalIcon=_m._yi;
using SettingsPages=_B._Db;
using SceneFlags=GameCore::_K;
#endif

namespace InFalsusChartExt
{
    /// <summary>Custom-only copy of _tN and its seven direct/four recursive confirmation bodies.</summary>
    internal sealed class OwnedCustomSongSelectFlow
    {
        private readonly SongSelectScene _source;
        private readonly CustomChartLaunchRequest _request;
        private readonly Func<bool> _owns;
        private readonly Action<Exception> _failure;
        private readonly Il2Cpp_K._NH _settings;
        private readonly int _sourceId,_sceneHandle;
        private readonly string _sceneName;
        private readonly ChartDifficultyFlag _selectedDifficulty;
        private readonly ushort _songId;
        private _nG _payload;
        private _nG _redirectPayload;
        private bool _redirecting,_reported;
        private readonly OwnedCustomSceneFlow.PreparedLoadDelegate _load;
        internal OwnedCustomSceneFlow.PreparedLoadDelegate PreparedLoad => _load;
        internal bool IsCurrentSource => SourceCurrent();
        private readonly Action _playAudio;
        private readonly Il2CppSystem.Action<UiModal> _Co,_Do,_hVA,_GwA,_fo,_hwA;
        private readonly Il2CppSystem.Action _go,_Fo,_HwA,_gwA,_iwA;

        internal static _nG PreparePayload(SongSelectScene source)
        {
            var row=source._rr[source._Rr];
            _nG payload=OwnedCustomSceneFlow.CopyPayload(SongSelectScene._xr);
            var previousMode=payload._iYA;
            payload._eKA(row._WEb,source._Sr);
            if ((byte)previousMode==3) payload._gKA();
            else payload._eKA(row._WEb,row._xEb);
            return payload;
        }

        internal OwnedCustomSongSelectFlow(SongSelectScene source,_nG payload,CustomChartLaunchRequest request,
            Func<bool> owns,Action<Exception> failure)
        {
            _source=source; _payload=payload; _request=request; _owns=owns; _failure=failure;
            _settings=Il2Cpp_K._NH._CEb;
            _sourceId=source.GetInstanceID(); var scene=source.gameObject.scene;
            _sceneHandle=scene.handle; _sceneName=scene.name; _selectedDifficulty=source._Sr; _songId=source._sr.Value;
            _playAudio=PlayAudio;
            _Co=Modal(Cancel); _Do=Modal(Store);
            if (request==null) return;
            _load=OwnedCustomSceneFlow.PrepareLoad<SongSelectScene>(source.dataAccess,_settings,payload,request,Fail);
            _redirectPayload=new _nG();
            _go=SettingsDone("go"); _Fo=SettingsDone("Fo"); _HwA=SettingsDone("HwA"); _gwA=SettingsDone("gwA");
            _iwA=ActionCallback(ContinueOfficial,true);
            _hVA=Modal(m=>ContinueTutorial(m,4,true,_gwA));
            _fo=Modal(m=>ContinueTutorial(m,32,false,_Fo));
            _hwA=Modal(m=>ContinueTutorial(m,64,false,_HwA));
            _GwA=Modal(RedirectOfficial);
        }
        internal void Begin()
        {
            if (!SourceCurrent() || _request==null) throw new InvalidOperationException("Custom start source changed");
            SongSelectScene._xr=OwnedCustomSceneFlow.CopyPayload(_payload);
            ChartDifficultyFlag difficulty=_source._Sr;
            if (difficulty==(ChartDifficultyFlag)2 && !_settings._VoA((TutorialFlags)4))
            {
                Confirm();
                CoreScene._c.UiModal._utA((TextKey)757,(TextKey)758,(ModalIcon)1,(ModalIcon)1,
                    (TextKey)760,(TextKey)759,_hVA,_GwA,true); return;
            }
            if (difficulty==(ChartDifficultyFlag)4 && !_settings._VoA((TutorialFlags)32))
            {
                Confirm(); CoreScene._c.UiModal._ttA((TextKey)761,(TextKey)762,(ModalIcon)0,(TextKey)383,_fo,true); return;
            }
            if (difficulty==(ChartDifficultyFlag)8 && !_settings._VoA((TutorialFlags)64))
            {
                Confirm(); CoreScene._c.UiModal._ttA((TextKey)763,(TextKey)764,(ModalIcon)0,(TextKey)383,_hwA,true); return;
            }
            if (!_settings._VoA((TutorialFlags)256)) { OpenSettings(_go); return; }
            Play();
        }
        internal void ShowUnavailable()
        {
            SongInfo song=_source._rr[_source._Rr]._WEb;
            SongId songId=song.Id;
            if (_source.dataAccess.PackData._vkA(ref songId) && !_source.dataAccess.PackData._VkA(ref songId))
                CoreScene._c.UiModal._utA((TextKey)1580,(TextKey)1581,(ModalIcon)1,(ModalIcon)0,
                    (TextKey)117,(TextKey)1582,_Co,_Do,false);
            _source._SN();
        }
        private void ContinueTutorial(UiModal modal,int flag,bool closeFirst,Il2CppSystem.Action completion)
        {
            if (closeFirst) modal._VtA();
            _settings._woA((TutorialFlags)flag);
            if (!_settings._VoA((TutorialFlags)256)) OpenSettings(completion);
            else Play();
            if (!closeFirst) modal._VtA();
        }
        private void OpenSettings(Il2CppSystem.Action completion)
        {
            Confirm();
            CoreScene._c._Cj(completion,SettingsPages._lH,(UiSettingsLayer._ib)1,null,false,null);
        }
        private void Confirm()
        { if (_request.Phase==CustomChartLaunchPhase.Instantiated) _request.Confirm(); }
        private void Play()
        {
            if (CustomSongLaunchRoutes.TryPlayAnomaly(_source, _request, SourceCurrent, ContinuePlay))
                return;
            ContinuePlay();
        }
        private void ContinuePlay()
        {
            PlayAudio();
            _s._wA<SongSelectScene>(_source.dataAccess,_settings,ref _payload,(SceneFlags)0);
        }
        private void PlayAudio() => Il2Cpp_J._zf._psA._oFA((Il2Cpp_J._fg)5,(Il2Cpp_J._IF._jF)8);
        private Il2CppSystem.Action SettingsDone(string originalBody)
            => ActionCallback(()=> { _settings._woA((TutorialFlags)256); Play(); });

        private void Cancel(UiModal modal)
        { modal._VtA(); _source.DisableInputEvents=false; _request?.Cancel(); }
        private void Store(UiModal modal)
        {
            PackId pack=_settings._aoA();
            Application.OpenURL(_source.dataAccess.PackData._NwA(ref pack));
            modal._VtA(); _source.DisableInputEvents=false; _request?.Cancel();
        }
        private void RedirectOfficial(UiModal modal)
        {
            // Complete _GwA/_kc._iwA copy. Resolve the actual final target before
            // releasing this custom model; the official path keeps its original _wA.
            var access=_source.dataAccess;
            SongId id=access.SongData._cpA(Il2Cpp_K._Lh._Gbb);
            SongInfo song=access.SongData._BpA(id);
            if (CustomSongRuntime.TryGetSongByRuntimeId(song.Id.Value,out _))
                throw new InvalidOperationException("Original tutorial redirect did not select an official song");
            _redirectPayload._IKA(); _redirectPayload._eKA(song,(ChartDifficultyFlag)2);
            _redirectPayload._gKA(); _redirectPayload._iYA=(Il2Cpp_K._wh)3;
            _redirecting=true; _request.Cancel();
            PlayAudio(); PlayAudio();
            if (!_settings._VoA((TutorialFlags)256))
                CoreScene._c._Cj(_iwA,SettingsPages._lH,(UiSettingsLayer._ib)1,null,false,null);
            else SubmitOfficial();
            modal._VtA();
        }
        private void ContinueOfficial() { _settings._woA((TutorialFlags)256); SubmitOfficial(); }
        private void SubmitOfficial()
        { _redirecting=false; PlayAudio(); _s._wA<SongSelectScene>(_source.dataAccess,_settings,ref _redirectPayload,(SceneFlags)3); }

        private bool SourceCurrent()
        {
            try
            {
                var scene=_source.gameObject.scene;
                return _owns() && _source.GetInstanceID()==_sourceId && scene.handle==_sceneHandle &&
                    scene.name==_sceneName && scene.IsValid() && scene.isLoaded &&
                    _source._sr.Value==_songId && _source._Sr==_selectedDifficulty;
            }
            catch { return false; }
        }
        private bool CanUse(bool official=false)
        {
            if (!SourceCurrent()) return false;
            if (official) return _redirecting;
            return _request==null || _request.Phase==CustomChartLaunchPhase.Instantiated || _request.Phase==CustomChartLaunchPhase.Confirming;
        }
        private Il2CppSystem.Action<UiModal> Modal(Action<UiModal> action)
        {
            var callback=DelegateSupport.ConvertDelegate<Il2CppSystem.Action<UiModal>>(new Action<UiModal>(modal=>
            { if (!CanUse()) return; try { if(modal==null) throw new InvalidOperationException("Custom original modal missing"); action(modal); } catch(Exception error) { Fail(error); } }));
            return _request==null ? callback : _request.RetainCallback(callback);
        }
        private Il2CppSystem.Action ActionCallback(Action action,bool official=false)
        {
            var callback=DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(new Action(()=>
            { if(!CanUse(official)) return; try { action(); } catch(Exception error) { Fail(error); } }));
            return _request.RetainCallback(callback);
        }
        private void Fail(Exception error)
        {
            _request?.Fail();
            try { if(SourceCurrent()) _source.DisableInputEvents=false; } catch { }
            if (_reported) return; _reported=true;
            try { _failure?.Invoke(error); } catch { }
        }
    }
}
