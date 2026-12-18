#if BEPINEX
extern alias GameCore;
#endif
using System;
using UnityEngine;
using Il2CppInterop.Runtime;
using InFalsusChartExt.CustomSong.Lifecycle;
#if MELONLOADER
using IfceRef0008;
using Il2Cppifapp.Game.Data;
using Il2Cppifapp.Game.Scenes;
using Il2Cppifapp.Game.UI.Common;
#if LAYER_CANVAS
using UiSettingsLayer = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasSettingsLayer;
using UiModal = Il2Cppifapp.Game.UI.LayerCanvas.LayerCanvasModal;
#else
using Il2Cppifapp.Game.UI.Settings;
#endif
using TextKey=Il2CppStr.Strings.Key;
using ModalIcon=IfceRef0140.IfceRef0141;
using SettingsPages=IfceRef0142.IfceRef0143;
#if LAYER_CANVAS
using SceneFlags = IfceRef0008.IfceRef0402;
#else
using SceneFlags=Il2Cpp.IfceRef0013;
#endif
#elif BEPINEX
using IfceRef0009;
using ifapp.Game.Data;
using ifapp.Game.Scenes;
using ifapp.Game.UI.Common;
#if LAYER_CANVAS
using UiModal = ifapp.Game.UI.LayerCanvas.LayerCanvasModal;
using UiSettingsLayer = ifapp.Game.UI.LayerCanvas.LayerCanvasSettingsLayer;
using TextKey=Str.Strings.Key;
using ModalIcon=IfceRef0144.IfceRef0141;
using SettingsPages=IfceRef0409.IfceRef0143;
using SceneFlags=GameCore::IfceRef0009.IfceRef0402;
#else
using ifapp.Game.UI.Settings;
using TextKey=Str.Strings.Key;
using ModalIcon=IfceRef0144.IfceRef0141;
using SettingsPages=IfceRef0145.IfceRef0143;
using SceneFlags=GameCore::IfceRef0013;
#endif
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
        private readonly IfceRef0012.IfceRef0043 _settings;
        private readonly int _sourceId;
        private readonly SceneKey _sceneHandle;
        private readonly string _sceneName;
        private readonly ChartDifficultyFlag _selectedDifficulty;
        private readonly ushort _songId;
        private IfceRef0064 _payload;
        private IfceRef0064 _redirectPayload;
        private bool _redirecting,_reported;
        private readonly OwnedCustomSceneFlow.PreparedLoadDelegate _load;
        internal OwnedCustomSceneFlow.PreparedLoadDelegate PreparedLoad => _load;
        internal bool IsCurrentSource => SourceCurrent();
        private readonly Action _playAudio;
        private readonly Il2CppSystem.Action<UiModal> _Co,_Do,_hVA,_GwA,_fo,_hwA;
        private readonly Il2CppSystem.Action _go,_Fo,_HwA,_gwA,_iwA;

        internal static IfceRef0064 PreparePayload(SongSelectScene source)
        {
            var row=source.IfceRef0066[source.IfceRef0067];
            IfceRef0064 payload=OwnedCustomSceneFlow.CopyPayload(SongSelectScene.IfceRef0146);
            var previousMode=payload.IfceRef0117;
            payload.IfceRef0147(row.IfceRef0068,source.IfceRef0057);
            if ((byte)previousMode==3) payload.IfceRef0148();
            else payload.IfceRef0147(row.IfceRef0068,row.IfceRef0149);
            return payload;
        }

        internal OwnedCustomSongSelectFlow(SongSelectScene source,IfceRef0064 payload,CustomChartLaunchRequest request,
            Func<bool> owns,Action<Exception> failure)
        {
            _source=source; _payload=payload; _request=request; _owns=owns; _failure=failure;
            _settings=IfceRef0012.IfceRef0043.IfceRef0044;
            _sourceId=source.GetInstanceID(); var scene=source.gameObject.scene;
            _sceneHandle=scene.IdentityKey(); _sceneName=scene.name; _selectedDifficulty=source.IfceRef0057; _songId=source.IfceRef0056.Value;
            _playAudio=PlayAudio;
            _Co=Modal(Cancel); _Do=Modal(Store);
            if (request==null) return;
            _load=OwnedCustomSceneFlow.PrepareLoad<SongSelectScene>(source.dataAccess,_settings,payload,request,Fail);
            _redirectPayload=new IfceRef0064();
            _go=SettingsDone("go"); _Fo=SettingsDone("Fo"); _HwA=SettingsDone("HwA"); _gwA=SettingsDone("gwA");
            _iwA=ActionCallback(ContinueOfficial,true);
#if LAYER_CANVAS
            _hVA=Modal(m=>ContinueTutorial(m,TutorialFlagsV2.EvoGameplayTutorialSeen,true,_gwA));
            _fo=Modal(m=>ContinueTutorial(m,TutorialFlagsV2.UltGameplayTutorialSeen,false,_Fo));
            _hwA=Modal(m=>ContinueTutorial(m,TutorialFlagsV2.FbdGameplayTutorialSeen,false,_HwA));
#else
            _hVA=Modal(m=>ContinueTutorial(m,4,true,_gwA));
            _fo=Modal(m=>ContinueTutorial(m,32,false,_Fo));
            _hwA=Modal(m=>ContinueTutorial(m,64,false,_HwA));
#endif
            _GwA=Modal(RedirectOfficial);
        }
        internal void Begin()
        {
            if (!SourceCurrent() || _request==null) throw new InvalidOperationException("Custom start source changed");
            SongSelectScene.IfceRef0146=OwnedCustomSceneFlow.CopyPayload(_payload);
            ChartDifficultyFlag difficulty=_source.IfceRef0057;
#if LAYER_CANVAS
            if (difficulty==(ChartDifficultyFlag)2 && !_settings.IfceRef0150(TutorialFlagsV2.EvoGameplayTutorialSeen))
            {
                Confirm();
                CoreScene.IfceRef0403.LayerCanvasModal.IfceRef0151((TextKey)757,(TextKey)758,(ModalIcon)1,(ModalIcon)1,
                    (TextKey)760,(TextKey)759,_hVA,_GwA,true,null); return;
            }
            if (difficulty==(ChartDifficultyFlag)4 && !_settings.IfceRef0150(TutorialFlagsV2.UltGameplayTutorialSeen))
            {
                Confirm(); CoreScene.IfceRef0403.LayerCanvasModal.IfceRef0152((TextKey)761,(TextKey)762,(ModalIcon)0,(TextKey)383,_fo,true,null); return;
            }
            if (difficulty==(ChartDifficultyFlag)8 && !_settings.IfceRef0150(TutorialFlagsV2.FbdGameplayTutorialSeen))
            {
                Confirm(); CoreScene.IfceRef0403.LayerCanvasModal.IfceRef0152((TextKey)763,(TextKey)764,(ModalIcon)0,(TextKey)383,_hwA,true,null); return;
            }
            if (!_settings.IfceRef0150(TutorialFlagsV2.ShownQuickSettingsInGame)) { OpenSettings(_go); return; }
#else
            if (difficulty==(ChartDifficultyFlag)2 && !_settings.IfceRef0150((TutorialFlags)4))
            {
                Confirm();
                CoreScene.IfceRef0084.UiModal.IfceRef0151((TextKey)757,(TextKey)758,(ModalIcon)1,(ModalIcon)1,
                    (TextKey)760,(TextKey)759,_hVA,_GwA,true); return;
            }
            if (difficulty==(ChartDifficultyFlag)4 && !_settings.IfceRef0150((TutorialFlags)32))
            {
                Confirm(); CoreScene.IfceRef0084.UiModal.IfceRef0152((TextKey)761,(TextKey)762,(ModalIcon)0,(TextKey)383,_fo,true); return;
            }
            if (difficulty==(ChartDifficultyFlag)8 && !_settings.IfceRef0150((TutorialFlags)64))
            {
                Confirm(); CoreScene.IfceRef0084.UiModal.IfceRef0152((TextKey)763,(TextKey)764,(ModalIcon)0,(TextKey)383,_hwA,true); return;
            }
            if (!_settings.IfceRef0150((TutorialFlags)256)) { OpenSettings(_go); return; }
#endif
            Play();
        }
        internal void ShowUnavailable()
        {
            SongInfo song=_source.IfceRef0066[_source.IfceRef0067].IfceRef0068;
            SongId songId=song.Id;
            if (_source.dataAccess.PackData.IfceRef0153(ref songId) && !_source.dataAccess.PackData.IfceRef0154(ref songId))
#if LAYER_CANVAS
                CoreScene.IfceRef0403.LayerCanvasModal.IfceRef0151((TextKey)1580,(TextKey)1581,(ModalIcon)1,(ModalIcon)0,
                    (TextKey)117,(TextKey)1582,_Co,_Do,false,null);
            _source.IfceRef0155();
        }
        private void ContinueTutorial(UiModal modal,TutorialFlagsV2 flag,bool closeFirst,Il2CppSystem.Action completion)
        {
            if (closeFirst) modal.IfceRef0156();
            _settings.IfceRef0157(flag);
            if (!_settings.IfceRef0150(TutorialFlagsV2.ShownQuickSettingsInGame)) OpenSettings(completion);
#else
                CoreScene.IfceRef0084.UiModal.IfceRef0151((TextKey)1580,(TextKey)1581,(ModalIcon)1,(ModalIcon)0,
                    (TextKey)117,(TextKey)1582,_Co,_Do,false);
            _source.IfceRef0155();
        }
        private void ContinueTutorial(UiModal modal,int flag,bool closeFirst,Il2CppSystem.Action completion)
        {
            if (closeFirst) modal.IfceRef0156();
            _settings.IfceRef0157((TutorialFlags)flag);
            if (!_settings.IfceRef0150((TutorialFlags)256)) OpenSettings(completion);
#endif
            else Play();
            if (!closeFirst) modal.IfceRef0156();
        }
        private void OpenSettings(Il2CppSystem.Action completion)
        {
            Confirm();
#if LAYER_CANVAS
            CoreScene.IfceRef0403.IfceRef0158(completion,SettingsPages.IfceRef0159,(UiSettingsLayer.IfceRef0160)25,null,null);
#else
            CoreScene.IfceRef0084.IfceRef0158(completion,SettingsPages.IfceRef0159,(UiSettingsLayer.IfceRef0160)1,null,false,null);
#endif
        }
        private void Confirm()
        { if (_request.Phase==CustomChartLaunchPhase.Instantiated) _request.Confirm(); }
        private void Play()
        {
            PlayAudio();
            IfceRef0065.IfceRef0087<SongSelectScene>(_source.dataAccess,_settings,ref _payload,(SceneFlags)0);
        }
        private void PlayAudio() => IfceRef0002.IfceRef0076.IfceRef0077.IfceRef0080((IfceRef0002.IfceRef0081)5,(IfceRef0002.IfceRef0033.IfceRef0082)8);
        private Il2CppSystem.Action SettingsDone(string originalBody)
#if LAYER_CANVAS
            => ActionCallback(()=> { _settings.IfceRef0157(TutorialFlagsV2.ShownQuickSettingsInGame); Play(); });
#else
            => ActionCallback(()=> { _settings.IfceRef0157((TutorialFlags)256); Play(); });
#endif

        private void Cancel(UiModal modal)
        { modal.IfceRef0156(); _source.DisableInputEvents=false; _request?.Cancel(); }
        private void Store(UiModal modal)
        {
            PackId pack=_settings.IfceRef0161();
            Application.OpenURL(_source.dataAccess.PackData.IfceRef0162(ref pack));
            modal.IfceRef0156(); _source.DisableInputEvents=false; _request?.Cancel();
        }
        private void RedirectOfficial(UiModal modal)
        {
            // Complete _GwA/_kc._iwA copy. Resolve the actual final target before
            // releasing this custom model; the official path keeps its original _wA.
            var access=_source.dataAccess;
            SongId id=access.SongData.IfceRef0163(IfceRef0012.IfceRef0164.IfceRef0165);
            SongInfo song=access.SongData.IfceRef0166(id);
            if (CustomSongRuntime.TryGetSongByRuntimeId(song.Id.Value,out _))
                throw new InvalidOperationException("Original tutorial redirect did not select an official song");
            _redirectPayload.IfceRef0135(); _redirectPayload.IfceRef0147(song,(ChartDifficultyFlag)2);
            _redirectPayload.IfceRef0148(); _redirectPayload.IfceRef0117=(IfceRef0012.IfceRef0167)3;
            _redirecting=true; _request.Cancel();
            PlayAudio(); PlayAudio();
#if LAYER_CANVAS
            if (!_settings.IfceRef0150(TutorialFlagsV2.ShownQuickSettingsInGame))
                CoreScene.IfceRef0403.IfceRef0158(_iwA,SettingsPages.IfceRef0159,(UiSettingsLayer.IfceRef0160)25,null,null);
            else SubmitOfficial();
            modal.IfceRef0156();
        }
        private void ContinueOfficial() { _settings.IfceRef0157(TutorialFlagsV2.ShownQuickSettingsInGame); SubmitOfficial(); }
#else
            if (!_settings.IfceRef0150((TutorialFlags)256))
                CoreScene.IfceRef0084.IfceRef0158(_iwA,SettingsPages.IfceRef0159,(UiSettingsLayer.IfceRef0160)1,null,false,null);
            else SubmitOfficial();
            modal.IfceRef0156();
        }
        private void ContinueOfficial() { _settings.IfceRef0157((TutorialFlags)256); SubmitOfficial(); }
#endif
        private void SubmitOfficial()
        { _redirecting=false; PlayAudio(); IfceRef0065.IfceRef0087<SongSelectScene>(_source.dataAccess,_settings,ref _redirectPayload,(SceneFlags)3); }

        private bool SourceCurrent()
        {
            try
            {
                var scene=_source.gameObject.scene;
                return _owns() && _source.GetInstanceID()==_sourceId && scene.IdentityKey()==_sceneHandle &&
                    scene.name==_sceneName && scene.IsValid() && scene.isLoaded &&
                    _source.IfceRef0056.Value==_songId && _source.IfceRef0057==_selectedDifficulty;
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
